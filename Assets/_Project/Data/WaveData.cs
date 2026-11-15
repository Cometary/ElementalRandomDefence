using UnityEngine;

[CreateAssetMenu(menuName = "ChemicalDefense/Wave Data")]
public class WaveData : ScriptableObject
{
    public int waveNumber;
    public EnemyData enemyData;
    public int enemyCount;
    public float spawnInterval;

    [Header("Boss Wave")]
    public bool hasBoss;
    public EnemyData bossData;
}