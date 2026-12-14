using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ClearedSymbolVisual
{
    public ColectionTypes Type;
    public Vector3 WorldPosition;
    public GameObject IconObject;

    public ClearedSymbolVisual(ColectionTypes type, Vector3 worldPosition, GameObject iconObject)
    {
        Type = type;
        WorldPosition = worldPosition;
        IconObject = iconObject;
    }
}

[Serializable]
public struct LineClearResult
{
    public int RowsCleared { get; }
    public int ColumnsCleared { get; }
    public int CellsCleared { get; }

    public int LinesCleared => RowsCleared + ColumnsCleared;

    // Adventure mode: symbols cleared per ColectionTypes
    public Dictionary<ColectionTypes, int> ClearedSymbols { get; }
    public List<ClearedSymbolVisual> ClearedSymbolVisuals { get; }

    // Block Armada special tiles (Classic, when their switch is on): blocks they cleared beyond
    // the full lines, and how many starfish went off. Both 0 otherwise.
    public int ExtraCellsCleared { get; }
    public int StarsFired { get; }
    public int HourglassesFired { get; }
    public int ChestsFired { get; }
    public int LettersFired { get; }
    public int PowersFired { get; }

    public LineClearResult(int rowsCleared, int columnsCleared, int cellsCleared, Dictionary<ColectionTypes, int> clearedSymbols = null, List<ClearedSymbolVisual> clearedSymbolVisuals = null, int extraCellsCleared = 0, int starsFired = 0, int hourglassesFired = 0, int chestsFired = 0, int lettersFired = 0, int powersFired = 0)
    {
        LettersFired = lettersFired;
        PowersFired = powersFired;
        ChestsFired = chestsFired;
        ExtraCellsCleared = extraCellsCleared;
        StarsFired = starsFired;
        HourglassesFired = hourglassesFired;
        RowsCleared = rowsCleared;
        ColumnsCleared = columnsCleared;
        CellsCleared = cellsCleared;
        ClearedSymbols = clearedSymbols;
        ClearedSymbolVisuals = clearedSymbolVisuals;
    }
}
