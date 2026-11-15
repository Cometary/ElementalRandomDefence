/// <summary>
/// 창고에 보관된 유닛 한 항목.
/// UnitData + 스택 수를 보관한다.
/// </summary>
[System.Serializable]
public class StorageEntry
{
    public UnitData UnitData;
    public int StackCount;

    public StorageEntry(UnitData data, int stackCount)
    {
        UnitData = data;
        StackCount = stackCount;
    }
}