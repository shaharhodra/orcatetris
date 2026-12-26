using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A game left in the middle, as it is written to the device: the board, the tray, the score and
/// everything else needed to go on from the same place. Each kind of game (plain Classic, Pirate
/// mode, Adventure) keeps its own, so moving between them loses nothing. SavedGameKeeper fills it
/// in and puts it back.
/// </summary>
[Serializable]
public class SavedGame
{
    /// <summary>Raise this when an older save can no longer be read; such a save is then left out.</summary>
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;

    public int level;                       // Adventure's level; the others do not check it
    public int columns, rows;
    public int theme = -1;                  // the sea: -1 is the one a game starts with
    public List<SavedBlock> blocks = new List<SavedBlock>();
    public List<SavedPiece> tray = new List<SavedPiece>();
    public int wave;                        // Adventure's fixed trays: the next one
    public int refillsSinceGift;

    public List<SavedTarget> targets = new List<SavedTarget>();     // Adventure: what is left to collect

    // Classic and Pirate mode.
    public int score, coinSteps, coinsEarned, bestToBeat, revivesUsed;
    public int clearsInARow, linesInCombo, missesInARow;
    public bool newBestSaid;

    public bool pirate;
    public SavedPirateGame armada = new SavedPirateGame();          // only when pirate

    public string ToJson() => JsonUtility.ToJson(this);

    /// <summary>Reads a save; null when there is none, or when it cannot be played on from.</summary>
    public static SavedGame Parse(string json)
    {
        if (string.IsNullOrEmpty(json)) return null;
        SavedGame game;
        try { game = JsonUtility.FromJson<SavedGame>(json); }
        catch (ArgumentException) { return null; }
        return game != null && game.IsPlayable ? game : null;
    }

    private bool IsPlayable
    {
        get
        {
            if (version != CurrentVersion || columns <= 0 || rows <= 0) return false;
            if (blocks == null || targets == null || tray == null || tray.Count == 0) return false;
            foreach (SavedBlock b in blocks)
                if (b.x < 0 || b.y < 0 || b.x >= columns || b.y >= rows) return false;
            foreach (SavedPiece p in tray)
                if (string.IsNullOrEmpty(p.name)) return false;
            return !pirate || armada != null && armada.battle;
        }
    }
}

/// <summary>The look of a gem: the theme it was dressed by and which of its colours. NoColour when unknown.</summary>
[Serializable]
public class SavedLook
{
    public const int NoColour = -1;
    public int theme = -1;
    public int colour = NoColour;
}

/// <summary>A filled cell of the board.</summary>
[Serializable]
public class SavedBlock
{
    public int x, y;
    public int symbol = -1;                 // Adventure's symbol, -1 for none
    public SavedLook look = new SavedLook();
    public int special;                     // a BlockArmadaSpecial
    public int count;                       // pieces left before a shark bites
    public bool chained;
}

/// <summary>A piece in the tray or in the save box.</summary>
[Serializable]
public class SavedPiece
{
    public int slot;
    public string name;                     // its prefab
    public bool fromWave;                   // dealt by a level's fixed tray, which has prefabs of its own
    public bool gift;
    public SavedLook look = new SavedLook();
    public int special;                     // a BlockArmadaSpecial on one of its blocks,
    public int specialChild = -1;           // and on which of its children
    public List<SavedSymbol> symbols = new List<SavedSymbol>();
}

/// <summary>A symbol on one block of a piece.</summary>
[Serializable]
public class SavedSymbol
{
    public int type;
    public int x, y;
}

/// <summary>What is left of one of Adventure's targets.</summary>
[Serializable]
public class SavedTarget
{
    public int type, left;
}

/// <summary>What only Pirate mode has.</summary>
[Serializable]
public class SavedPirateGame
{
    public bool battle;                     // false in a save from before the ships' battle, which had a clock
    public float timePlayed;
    public int sunk, hearts, foeLeft;       // see BlockArmadaBattle
    public bool sinking;                    // the pirates were going down already, and the points for it given
    public int streak;

    public float nextShot, nextShark;       // in seconds of play

    public int traysDealt;
    public bool chestDealt, letterDealt;

    public int orcaLetters;
    public bool orcaUsed;

    public bool boxOpen;
    public List<SavedPiece> boxed = new List<SavedPiece>();         // the piece in the save box, if any

    public int lines, bestCombo, powers, blocked, comboNow;         // for the end screen

    public List<string> met = new List<string>(), kinds = new List<string>();      // see BlockArmadaPace
    public bool anyNew;
    public float lastNewAt;
}
