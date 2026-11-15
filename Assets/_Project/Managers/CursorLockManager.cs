using UnityEngine;

/// <summary>
/// 마우스 커서를 게임 창 안에 가둔다.
/// Esc 키로 잠금을 해제하고, 게임 화면 클릭 시 다시 잠근다.
/// 대부분의 PC 게임과 동일한 방식.
/// </summary>
public class CursorLockManager : MonoBehaviour
{
    public static CursorLockManager Instance { get; private set; }

    [Header("설정")]
    [SerializeField] private bool _lockOnStart = false;
    [SerializeField] private KeyCode _unlockKey = KeyCode.Escape;

    public bool IsLocked { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (_lockOnStart)
            LockCursor();
    }

    private void Update()
    {
        // Esc → 커서 해제
        if (Input.GetKeyDown(_unlockKey))
        {
            UnlockCursor();
        }

        // 커서가 풀린 상태에서 게임 화면 클릭 → 다시 잠금
        if (!IsLocked && Input.GetMouseButtonDown(0))
        {
            if (!IsPointerOverUI())
                LockCursor();
        }
    }

    /// <summary>
    /// 커서를 게임 창 안에 가둔다.
    /// </summary>
    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = true;
        IsLocked = true;
    }

    /// <summary>
    /// 커서 잠금을 해제한다.
    /// </summary>
    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        IsLocked = false;
    }

    /// <summary>
    /// 게임 오버 등에서 커서를 강제로 풀 때 사용.
    /// </summary>
    public void ForceUnlock()
    {
        UnlockCursor();
    }

    private bool IsPointerOverUI()
    {
        return UnityEngine.EventSystems.EventSystem.current != null &&
               UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
    }

    /// <summary>
    /// 게임 창이 포커스를 잃으면 커서를 푼다.
    /// </summary>
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            UnlockCursor();
    }
}