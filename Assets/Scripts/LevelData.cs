using UnityEngine;

[System.Serializable]
public class TileRow
{
    public TileType[] cols = new TileType[5];
}

[CreateAssetMenu(fileName = "LevelData", menuName = "Game/Level Data")]
public class LevelData : ScriptableObject
{
    public int maxMoves = 20;
    public TileRow[] targetPattern = new TileRow[5]
    {
        new TileRow(), new TileRow(), new TileRow(), new TileRow(), new TileRow()
    };

    public TileType GetTarget(int row, int col) => targetPattern[row].cols[col];
}
