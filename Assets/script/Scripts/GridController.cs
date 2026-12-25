using UnityEngine;

public class GridController : MonoBehaviour
{
    [SerializeField] private GridBoard board;

   
    private void Awake()
    {
       
        GameManager.instance.OnDataLoaded += HandleOnDataLoadedEvent;
        gameObject.AddComponent<SavedGameKeeper>();
    
    }

    void OnDestroy()
    {
        if (GameManager.instance != null)
			GameManager.instance.OnDataLoaded -= HandleOnDataLoadedEvent;
    }

    protected void HandleOnDataLoadedEvent(LevelData levelData)
    {
        if (board == null)
            return;

        if (levelData.InitialBlocks != null && levelData.InitialBlocks.Count > 0)
        {
            // Pass initial blocks to the board before rebuilding (they'll be applied after BuildGrid)
            board.SetInitialBlocks(levelData.InitialBlocks);
        }

        // Resume the exact board the player left, instead of a new layout — including the case
        // where they'd cleared the board completely.
        SavedGame saved = SavedGameKeeper.For(levelData);
        if (saved != null)
            board.SetSavedBlocks(saved.blocks);

        board.ApplySize(levelData.GridColumns, levelData.GridRows);
    }
}
