using UnityEngine;

/// <summary>
/// RTS 스타일 카메라 컨트롤러.
/// - 마우스 휠: 줌
/// - 방향키/WASD: 맵 이동
/// - 화면 가장자리: 자동 스크롤
/// - 우클릭 드래그: 맵 이동
/// - Option+좌클릭 드래그: 회전
/// - 미니맵 클릭: 해당 위치로 즉시 이동
/// </summary>
public class TopDownCamera : MonoBehaviour
{
    [Header("기준점")]
    [SerializeField] private Vector3 _lookAtCenter = new Vector3(3f, 0f, 3f);

    [Header("줌")]
    [SerializeField] private float _defaultHeight = 18f;
    [SerializeField] private float _minHeight = 5f;
    [SerializeField] private float _maxHeight = 40f;
    [SerializeField] private float _zoomSpeed = 2f;
    [SerializeField] private float _zoomSmooth = 8f;

    [Header("키보드 이동")]
    [SerializeField] private float _keyMoveSpeed = 20f;

    [Header("화면 가장자리 스크롤")]
    [SerializeField] private bool _edgeScrollEnabled = true;
    [SerializeField] private float _edgeScrollBorder = 20f;
    [SerializeField] private float _edgeScrollSpeed = 15f;

    [Header("드래그 이동")]
    [SerializeField] private float _dragSpeed = 0.5f;

    [Header("맵 경계")]
    [SerializeField] private Vector2 _mapMinBounds = new Vector2(-20f, -20f);
    [SerializeField] private Vector2 _mapMaxBounds = new Vector2(80f, 40f);

    [Header("회전")]
    [SerializeField] private float _rotateSpeed = 3f;
    [SerializeField] private float _keyRotateSpeed = 90f;
    [SerializeField] private float _defaultTilt = 75f;
    [SerializeField] private float _minTilt = 20f;
    [SerializeField] private float _maxTilt = 89f;

    public Vector3 LookAtCenter => _lookAtCenter;
    public Vector2 MapMinBounds => _mapMinBounds;
    public Vector2 MapMaxBounds => _mapMaxBounds;

    private float _targetHeight;
    private float _currentYaw;
    private float _currentTilt;
    private Vector3 _lastMousePos;
    private bool _isDragging;
    private bool _isRotating;

    private void Start()
    {
        _targetHeight = _defaultHeight;
        _currentYaw = 0f;
        _currentTilt = _defaultTilt;
        ApplyPosition();
    }

    private void LateUpdate()
    {
        HandleZoom();
        HandleKeyboardMove();
        HandleEdgeScroll();
        HandleDragMove();
        HandleRotation();
        HandleKeyboardRotate();
        ClampPosition();
        ApplyPosition();
    }

    /// <summary>
    /// 마우스 휠 줌. UI 위에서는 무시.
    /// </summary>
    private void HandleZoom()
    {
        if (IsPointerOverUI()) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
        {
            _targetHeight -= scroll * _zoomSpeed * _targetHeight;
            _targetHeight = Mathf.Clamp(_targetHeight, _minHeight, _maxHeight);
        }
    }

    /// <summary>
    /// 방향키 또는 WASD로 맵 이동.
    /// 카메라 회전 방향에 맞춰 이동한다.
    /// </summary>
    private void HandleKeyboardMove()
    {
        float h = 0f, v = 0f;

        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) h -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) h += 1f;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) v -= 1f;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) v += 1f;

        if (h == 0f && v == 0f) return;

        MoveByInput(h, v, _keyMoveSpeed);
    }

    /// <summary>
    /// 마우스가 화면 가장자리에 있으면 자동 스크롤.
    /// </summary>
    private void HandleEdgeScroll()
    {
        if (!_edgeScrollEnabled) return;
        if (_isDragging || _isRotating) return;
        if (IsPointerOverUI()) return; // 하단 바 버튼 위에서는 화면이 밀리지 않게

        Vector3 mouse = Input.mousePosition;
        float h = 0f, v = 0f;

        if (mouse.x < _edgeScrollBorder) h -= 1f;
        else if (mouse.x > Screen.width - _edgeScrollBorder) h += 1f;

        if (mouse.y < _edgeScrollBorder) v -= 1f;
        else if (mouse.y > Screen.height - _edgeScrollBorder) v += 1f;

        if (h == 0f && v == 0f) return;

        // 화면 밖으로 마우스가 나간 경우는 무시
        if (mouse.x < 0 || mouse.x > Screen.width ||
            mouse.y < 0 || mouse.y > Screen.height) return;

        MoveByInput(h, v, _edgeScrollSpeed);
    }

    /// <summary>
    /// 우클릭 드래그로 맵 이동.
    /// </summary>
    private void HandleDragMove()
    {
        if (Input.GetMouseButtonDown(1))
        {
            if (IsPointerOverUI()) return;
            _isDragging = true;
            _lastMousePos = Input.mousePosition;
        }

        if (Input.GetMouseButtonUp(1))
            _isDragging = false;

        if (!_isDragging) return;

        Vector3 delta = Input.mousePosition - _lastMousePos;
        _lastMousePos = Input.mousePosition;

        MoveByInput(-delta.x * _dragSpeed, -delta.y * _dragSpeed, 1f);
    }

    /// <summary>
    /// 입력 방향을 카메라 회전에 맞춰 월드 좌표로 변환하여 이동한다.
    /// </summary>
    private void MoveByInput(float h, float v, float speed)
    {
        float yawRad = _currentYaw * Mathf.Deg2Rad;
        float dt = Time.unscaledDeltaTime;

        float dx = h * speed * dt;
        float dz = v * speed * dt;

        _lookAtCenter.x += dx * Mathf.Cos(yawRad) + dz * Mathf.Sin(yawRad);
        _lookAtCenter.z += -dx * Mathf.Sin(yawRad) + dz * Mathf.Cos(yawRad);
    }

    /// <summary>
    /// Option(Alt) + 좌클릭 드래그 또는 중클릭으로 회전.
    /// </summary>
    private void HandleRotation()
    {
        bool altHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

        if (Input.GetMouseButtonDown(2) || (altHeld && Input.GetMouseButtonDown(0)))
        {
            if (IsPointerOverUI()) return;
            _isRotating = true;
            _lastMousePos = Input.mousePosition;
        }

        if (_isRotating && (Input.GetMouseButtonUp(2) || Input.GetMouseButtonUp(0)))
            _isRotating = false;

        if (!_isRotating) return;

        Vector3 delta = Input.mousePosition - _lastMousePos;
        _lastMousePos = Input.mousePosition;

        _currentYaw += delta.x * _rotateSpeed * Time.unscaledDeltaTime;
        _currentTilt -= delta.y * _rotateSpeed * Time.unscaledDeltaTime;
        _currentTilt = Mathf.Clamp(_currentTilt, _minTilt, _maxTilt);
    }

    /// <summary>
    /// Q/E 회전, F5 리셋.
    /// </summary>
    private void HandleKeyboardRotate()
    {
        if (Input.GetKey(KeyCode.Q))
            _currentYaw -= _keyRotateSpeed * Time.unscaledDeltaTime;

        if (Input.GetKey(KeyCode.E))
            _currentYaw += _keyRotateSpeed * Time.unscaledDeltaTime;

        if (Input.GetKeyDown(KeyCode.F5))
            ResetView();
    }

    /// <summary>
    /// 카메라가 맵 경계를 벗어나지 않도록 제한한다.
    /// </summary>
    private void ClampPosition()
    {
        _lookAtCenter.x = Mathf.Clamp(_lookAtCenter.x, _mapMinBounds.x, _mapMaxBounds.x);
        _lookAtCenter.z = Mathf.Clamp(_lookAtCenter.z, _mapMinBounds.y, _mapMaxBounds.y);
    }

    private void ApplyPosition()
    {
        float currentHeight = transform.position.y;
        float smoothedHeight = Mathf.Lerp(currentHeight, _targetHeight,
            Time.unscaledDeltaTime * _zoomSmooth);

        float tiltRad = _currentTilt * Mathf.Deg2Rad;
        float yawRad = _currentYaw * Mathf.Deg2Rad;
        float distance = smoothedHeight / Mathf.Sin(tiltRad);
        float horizontalDist = distance * Mathf.Cos(tiltRad);

        Vector3 cameraPos = new Vector3(
            _lookAtCenter.x - horizontalDist * Mathf.Sin(yawRad),
            smoothedHeight,
            _lookAtCenter.z - horizontalDist * Mathf.Cos(yawRad)
        );

        transform.position = cameraPos;
        transform.rotation = Quaternion.Euler(_currentTilt, _currentYaw, 0f);
    }

    /// <summary>
    /// 기본 시점으로 리셋한다.
    /// </summary>
    public void ResetView()
    {
        _targetHeight = _defaultHeight;
        _currentYaw = 0f;
        _currentTilt = _defaultTilt;
    }

    /// <summary>
    /// 특정 월드 좌표로 즉시 이동한다. 미니맵 클릭에서 호출.
    /// </summary>
    public void JumpTo(Vector3 worldPos)
    {
        _lookAtCenter.x = worldPos.x;
        _lookAtCenter.z = worldPos.z;
        ClampPosition();
    }

    /// <summary>
    /// 합성표 공간으로 이동한다.
    /// </summary>
    public void MoveToRecipeArea(Vector3 recipeOrigin)
    {
        // 가로로 6개 학원이 배치되므로 중앙 지점으로 이동
        JumpTo(recipeOrigin + new Vector3(35f, 0f, -6f));
        _targetHeight = 35f;
        _currentTilt = 70f;
    }

    /// <summary>
    /// 전투 맵으로 되돌린다.
    /// </summary>
    public void ReturnToBattleArea()
    {
        JumpTo(new Vector3(3f, 0f, 3f));
        ResetView();
    }

    private bool IsPointerOverUI()
    {
        return UnityEngine.EventSystems.EventSystem.current != null &&
               UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
    }
}