using UnityEngine;
using System.Collections.Generic;
using Meta.XR.BuildingBlocks.AIBlocks;

/// <summary>
/// Drives the ObjectDetectionAgent manually.
/// IMPORTANT: set the agent's "Detect Every N Frames" to 0 in the Inspector,
/// otherwise the agent runs its own detection loop on top of these requests.
/// </summary>
public class CardDetectionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ObjectDetectionAgent detectionAgent;
    [SerializeField] private CardHandScanner scanner;
    [SerializeField] private CardRecognizer cardRecognizer;

    [Tooltip("Used to pause inference outside the player's turn.")]
    [SerializeField] private GameManager gameManager;

    [Header("Scan loop")]
    [Tooltip("Seconds between inference requests during the initial hand scan.")]
    [SerializeField] private float scanInterval = 0.2f;

    [Tooltip("Seconds between inference requests while waiting for the player to play a card.")]
    [SerializeField] private float playScanInterval = 0.5f;

    [SerializeField] private float responseTimeout = 3f;

    [Header("Detection power")]
    [SerializeField] private float startupDelay = 1f;

    [Tooltip("Keep the agent enabled after its first activation instead of switching it " +
             "off between phases. Avoids re-initialization hitches. Requires the agent's " +
             "Detect Every N Frames to be 0 so it stays idle when not requested.")]
    [SerializeField] private bool keepAgentAlive = false;

    [Header("Play detection")]
    [Tooltip("Consecutive detections required before playing a card.")]
    [SerializeField] private int requiredStablePlayFrames = 3;

    [Tooltip("Empty detection responses required before another card can be played.")]
    [SerializeField] private int requiredEmptyFrames = 2;

    [Header("Debug")]
    [Tooltip("Per-response logging. Debug.Log is expensive on Quest; leave off in builds.")]
    [SerializeField] private bool verboseLogging = false;

    private Suit lastSubmittedSuit;
    private int lastSubmittedRank;
    private int lastCardMissingFrames;

    private bool playArmed;

    // Reused every response to avoid garbage-collection spikes.
    private readonly List<BoxData> detectedCards = new List<BoxData>();
    private readonly List<(string label, float confidence)> scanResults =
        new List<(string label, float confidence)>();

    private bool inferencePending;
    private bool detectionActive;
    private bool playDetectionEnabled;
    private bool agentInitialized;

    private float readyTime;
    private float lastRequestTime = float.NegativeInfinity;

    private Suit candidateSuit;
    private int candidateRank;
    private int candidateFrames;

    private bool cardAlreadySubmitted;
    private int emptyFrames;

    private void Awake()
    {
        if (detectionAgent == null)
            Debug.LogError("[CardDetectionManager] Detection agent is missing.");

        if (scanner == null)
            Debug.LogError("[CardDetectionManager] CardHandScanner is missing.");

        if (cardRecognizer == null)
            cardRecognizer = FindFirstObjectByType<CardRecognizer>();

        if (gameManager == null)
            gameManager = FindFirstObjectByType<GameManager>();
    }

    private void OnEnable()
    {
        if (detectionAgent != null)
            detectionAgent.OnDetectionResponseReceived.AddListener(OnCardsDetected);
    }

    private void OnDisable()
    {
        if (detectionAgent != null)
            detectionAgent.OnDetectionResponseReceived.RemoveListener(OnCardsDetected);

        inferencePending = false;
    }

    private void Update()
    {
        bool handScanActive = scanner != null && scanner.IsScanning;

        // "Powered" = the agent is switched on for this phase of the game.
        bool wantPowered = handScanActive || playDetectionEnabled;

        if (wantPowered != detectionActive)
            SetDetectionActive(wantPowered);

        if (!wantPowered)
        {
            inferencePending = false;
            return;
        }

        // Only request inference when a result can actually be used.
        bool wantInference = handScanActive || IsPlayerWaitingToPlay();

        if (!wantInference)
            return;

        if (Time.time < readyTime)
            return;

        float sinceLast = Time.time - lastRequestTime;

        if (inferencePending && sinceLast < responseTimeout)
            return;

        float interval = handScanActive ? scanInterval : playScanInterval;

        if (sinceLast < interval)
            return;

        ScanCards();
    }

    // True only on the player's turn, while no turn is resolving and the game is live.
    private bool IsPlayerWaitingToPlay()
    {
        if (!playDetectionEnabled)
            return false;

        if (gameManager == null)
            return true; // No reference: fall back to always scanning.

        GameState state = gameManager.gameState;

        if (state == null || state.gameOver)
            return false;

        return state.currentTurn == 0 && !gameManager.IsProcessingTurn;
    }

    private void OnCardsDetected(List<BoxData> detections)
    {
        inferencePending = false;

        detectedCards.Clear();
        if (detections != null)
            detectedCards.AddRange(detections);

        if (verboseLogging)
        {
            Debug.Log(
                $"[CardDetectionManager] Received {detectedCards.Count} detections " +
                $"(HandScan={scanner != null && scanner.IsScanning}, PlayMode={playDetectionEnabled})"
            );

            foreach (var card in detectedCards)
                Debug.Log($"[CardDetectionManager] Detected label: '{card.label}'");
        }

        // Initial hand scanning.
        if (scanner != null && scanner.IsScanning)
        {
            scanResults.Clear();

            foreach (var card in detectedCards)
                scanResults.Add((card.label, 1f));

            scanner.ReportDetections(scanResults);
            return;
        }

        // In-match card recognition. Ignore late responses that arrive
        // after the player's turn has ended.
        if (IsPlayerWaitingToPlay())
            ProcessPlayDetection(detectedCards);
    }

    private void ProcessPlayDetection(List<BoxData> detections)
    {
        // First, check whether the previously played card is still visible.
        if (cardAlreadySubmitted)
        {
            bool previousCardVisible = false;

            foreach (var box in detections)
            {
                if (CardHandScanner.ParseLabel(box.label, out Suit suit, out int rank) &&
                    suit == lastSubmittedSuit &&
                    rank == lastSubmittedRank)
                {
                    previousCardVisible = true;
                    break;
                }
            }

            if (previousCardVisible)
            {
                lastCardMissingFrames = 0;
                return;
            }

            lastCardMissingFrames++;

            if (lastCardMissingFrames >= requiredEmptyFrames)
            {
                cardAlreadySubmitted = false;
                lastCardMissingFrames = 0;
                candidateFrames = 0;

                cardRecognizer?.OnCardLost();

                if (verboseLogging)
                    Debug.Log("[CardDetectionManager] Previous card removed. Ready for the next card.");
            }

            // Wait for another inference response before accepting a new card.
            return;
        }

        // Find a valid card in the current response.
        bool foundValidCard = false;
        Suit detectedSuit = default;
        int detectedRank = 0;

        foreach (var box in detections)
        {
            if (CardHandScanner.ParseLabel(box.label, out Suit suit, out int rank) &&
                (rank == 2 || rank == 4 || rank == 6 || rank == 8))
            {
                detectedSuit = suit;
                detectedRank = rank;
                foundValidCard = true;
                break;
            }
        }

        if (!foundValidCard)
        {
            candidateFrames = 0;
            emptyFrames++;
            return;
        }

        emptyFrames = 0;

        if (!playArmed)
            return;

        // Require consecutive detections of the same card.
        if (candidateFrames > 0 &&
            candidateSuit == detectedSuit &&
            candidateRank == detectedRank)
        {
            candidateFrames++;
        }
        else
        {
            candidateSuit = detectedSuit;
            candidateRank = detectedRank;
            candidateFrames = 1;
        }

        if (verboseLogging)
            Debug.Log(
                $"[CardDetectionManager] Candidate: {detectedSuit} {detectedRank}, " +
                $"Stable={candidateFrames}/{requiredStablePlayFrames}"
            );

        if (candidateFrames >= requiredStablePlayFrames)
        {
            lastSubmittedSuit = detectedSuit;
            lastSubmittedRank = detectedRank;

            cardAlreadySubmitted = true;
            lastCardMissingFrames = 0;
            candidateFrames = 0;

            Debug.Log($"[CardDetectionManager] SUBMITTING: {detectedSuit} {detectedRank}");

            if (cardRecognizer != null)
                cardRecognizer.OnCardDetected(detectedSuit, detectedRank);
            else
                Debug.LogError("[CardDetectionManager] CardRecognizer is missing!");
        }
    }

    public void SetPlayDetectionActive(bool active)
    {
        playDetectionEnabled = active;

        candidateFrames = 0;
        emptyFrames = 0;
        cardAlreadySubmitted = false;
        playArmed = active;

        lastCardMissingFrames = 0;
        lastSubmittedRank = 0;

        if (!active && cardRecognizer != null)
            cardRecognizer.OnCardLost();

        if (verboseLogging)
            Debug.Log($"[CardDetectionManager] Play detection: {active}, Armed: {playArmed}");
    }

    public List<BoxData> GetDetectedCards()
    {
        return new List<BoxData>(detectedCards);
    }

    public List<string> GetDetectedCardLabels()
    {
        List<string> labels = new List<string>(detectedCards.Count);

        foreach (var card in detectedCards)
            labels.Add(card.label);

        return labels;
    }

    private void SetDetectionActive(bool active)
    {
        detectionActive = active;
        inferencePending = false;

        if (active)
        {
            // Skip the warm-up delay if the agent never went to sleep.
            readyTime = (keepAgentAlive && agentInitialized)
                ? Time.time
                : Time.time + startupDelay;
        }

        if (detectionAgent == null)
            return;

        // Keeping the agent alive avoids reloading the model on the next activation.
        if (!active && keepAgentAlive)
            return;

        if (active)
            agentInitialized = true;

        if (detectionAgent.gameObject != gameObject)
        {
            detectionAgent.gameObject.SetActive(active);
        }
        else
        {
            Debug.LogWarning(
                "[CardDetectionManager] Detection agent shares this GameObject. " +
                "It cannot deactivate its own GameObject."
            );
        }

        detectionAgent.enabled = active;
    }

    private void ScanCards()
    {
        if (detectionAgent == null)
            return;

        if (verboseLogging)
            Debug.Log("[CardDetectionManager] Calling object detection inference.");

        inferencePending = true;
        lastRequestTime = Time.time;

        detectionAgent.CallInference();
    }
}