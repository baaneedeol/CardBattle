
using System.Collections.Generic;
using UnityEngine;

public class GameFlow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TablePlacer placer;
    [SerializeField] private CardHandScanner scanner;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameState gameState;
    [SerializeField] private CardEffectPlayer effects;
    [SerializeField] private Mixed_Reality_UI ui;
    [SerializeField] private GameObject startPanel;
    [SerializeField] private CardDetectionManager detectionManager;

    public GameBoard board;

    // Card instances created from recognized cards, in scan (= slot) order.
    private readonly List<Card> scannedCards = new List<Card>();

    public event System.Action MatchReady;

    public bool IsMatchReady { get; private set; }

    private void OnEnable()
    {
        Debug.Log("[GameFlow] OnEnable called!");

        if (placer != null)
        {
            Debug.Log("[GameFlow] Subscribing to TablePlacer events.");
            placer.Placed += OnPlaced;
            placer.Cleared += OnCleared;
        }
        else
        {
            Debug.LogError("[GameFlow] TablePlacer reference is NULL!");
        }

        if (scanner != null)
        {
            scanner.ScanProgress += OnScanProgress;
            scanner.CardLocked += OnCardLocked;
            scanner.HandScanned += OnHandScanned;
        }
        else
        {
            Debug.LogError("[GameFlow] CardHandScanner reference is NULL!");
        }

        if (gameManager != null)
        {
            gameManager.CardPlayed += OnCardPlayed;
            gameManager.GameEnded += OnGameEnded;
        }
        else
        {
            Debug.LogError("[GameFlow] GameManager reference is NULL!");
        }
    }

    private void OnDisable()
    {
        if (placer != null)
        {
            placer.Placed -= OnPlaced;
            placer.Cleared -= OnCleared;
        }

        if (scanner != null)
        {
            scanner.ScanProgress -= OnScanProgress;
            scanner.CardLocked -= OnCardLocked;
            scanner.HandScanned -= OnHandScanned;
            scanner.CancelScan();
        }

        if (gameManager != null)
        {
            gameManager.CardPlayed -= OnCardPlayed;
            gameManager.GameEnded -= OnGameEnded;
        }
    }


    public void BeginPlacement()
    {
        Debug.Log("In Placement");

        if (startPanel != null)
            startPanel.SetActive(false);

        ui?.showMessage(
            "Aim at a table, rotate with the stick, pull the trigger.",
            0f
        );

        placer.Begin();
    }

    private void OnPlaced(GameObject boardObj)
    {
        Debug.Log("[GameFlow] OnPlaced event received!");

        board = boardObj.GetComponent<GameBoard>();

        if (board == null)
        {
            Debug.LogError(
                "Board prefab has no GameBoard component."
            );
            return;
        }

        if (effects != null)
        {
            effects.SetEffectPoints(
                board.PlayerEffectPoint,
                board.OpponentEffectPoint
            );
        }

        // Table is placed: scan the player's physical hand before dealing.
        BeginHandScan();
        AudioManager.Instance?.StartPlaylist();
        AudioManager.Instance?.PlayBoardSpawn();
    }

    // CARD SCAN STEP
    private void BeginHandScan()
    {
        Debug.Log("[GameFlow] BeginHandScan called!");

        if (scanner == null)
        {
            Debug.LogError("[GameFlow] Scanner reference is NULL!");
            return;
        }

        int handSize = gameManager.startingHandSize;

        Debug.Log($"[GameFlow] Starting scan for {handSize} cards.");

        scannedCards.Clear();
        board.PrepareForScan();
        detectionManager?.SetPlayDetectionActive(false);

        scanner.BeginScan(handSize);

        Debug.Log($"[GameFlow] Scanner.IsScanning = {scanner.IsScanning}");
    }


    private void OnScanProgress(int found, int required)
    {
        if (found == 0 || found >= required)
            return;

        ui?.showMessage($"Scanned {found} / {required} cards...", 0f);
    }

    // Each recognized card is placed on the board immediately.
    private void OnCardLocked(Suit suit, int rank, int index)
    {
        if (board == null)
            return;

        Card card = new Card(suit, rank, Card.GetAbilityForSuit(suit));

        if (board.PlaceRecognizedCard(card, index))
            AudioManager.Instance?.PlayCardPickup();
            scannedCards.Add(card);
    }

    private void OnHandScanned(List<(Suit suit, int rank)> cards)
    {
        if (board == null)
            return;

        StartMatch(scannedCards);

        // The initial hand scan is complete. Now recognize cards being played.
        detectionManager?.SetPlayDetectionActive(true);

        ui?.showMessage(
            "Your turn! Show one card to the camera to play it.",
            0f
        );
    }

    private void StartMatch(IList<Card> scannedHand)
    {
        gameManager.StartGame(scannedHand);

        if (scannedHand != null)
        {
            // Player cards are already on the board; add the AI hand only.
            board.DealAIHand(gameState.players[1]);
        }
        else
        {
            board.DealHands(
                gameState.players[0],
                gameState.players[1]
            );
        }

        IsMatchReady = true;

        MatchReady?.Invoke();
    }

    private void OnCleared()
    {
        detectionManager?.SetPlayDetectionActive(false);
        IsMatchReady = false;

        if (scanner != null)
            scanner.CancelScan();

        scannedCards.Clear();

        gameManager.EndMatch();

        board = null;

        ui?.showMessage(
            "Aim at a table and pull the trigger.",
            0f
        );
    }

    private void OnGameEnded()
    {
        IsMatchReady = false;

        // Keep the board available until the user
        // chooses Restart or Exit.
    }

    public void RestartMatch()
    {
        if (board == null)
        {
            Debug.LogWarning(
                "Cannot restart: no board is currently placed."
            );
            return;
        }

        if (gameManager == null || gameManager.IsProcessingTurn)
        {
            Debug.LogWarning(
                "Cannot restart while a turn is processing."
            );
            return;
        }

        // Rescan so the new virtual hand matches the physical cards held.
        BeginHandScan();
    }

    public void ReturnToStartMenu()
    {
        AudioManager.Instance?.StopMusic();
        detectionManager?.SetPlayDetectionActive(false);
        IsMatchReady = false;

        if (scanner != null)
            scanner.CancelScan();

        // Stop the current match without deleting the placed board.
        if (gameManager != null)
            gameManager.EndMatch();

        // Reset the UI.
        if (ui != null)
            ui.PrepareForStartMenu();

        // Return to the start panel.
        if (startPanel != null)
            startPanel.SetActive(true);
    }

    private void OnCardPlayed(Card card, bool byPlayer)
    {
        if (board != null)
            board.PlayCard(card, byPlayer);
            AudioManager.Instance?.PlayCardPlace();
    }
}
