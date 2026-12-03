// using UnityEngine;
// using System.Collections.Generic;
// using Meta.XR.BuildingBlocks.AIBlocks;

// public class CardDetectionManager : MonoBehaviour
// {
//     [Header("References")]
//     [SerializeField]
//     private ObjectDetectionAgent detectionAgent;

//     [Tooltip("Receives every detection result while a hand scan is running.")]
//     [SerializeField]
//     private CardHandScanner scanner;

//     [Header("Scan loop")]
//     [Tooltip("Minimum seconds between inference requests while scanning.")]
//     [SerializeField] private float scanInterval = 0.2f;

//     [Tooltip("If a response never arrives, request again after this many seconds.")]
//     [SerializeField] private float responseTimeout = 3f;

//     [Header("Detection power")]
//     [Tooltip("Seconds to wait after switching the agent on before the first request.")]
//     [SerializeField] private float startupDelay = 1f;

//     private List<BoxData> detectedCards = new List<BoxData>();

//     private bool inferencePending;
//     private bool detectionActive;
//     private float readyTime;
//     private float lastRequestTime = float.NegativeInfinity;

//     private void OnEnable()
//     {
//         detectionAgent.OnDetectionResponseReceived
//             .AddListener(OnCardsDetected);
//     }

//     private void OnDisable()
//     {
//         detectionAgent.OnDetectionResponseReceived
//             .RemoveListener(OnCardsDetected);

//         inferencePending = false;
//     }

//     // Detection is disabled at startup. It is switched on when the hand scan
//     // begins (after the table is placed) and off again when the scan ends.
//     // While on, inference is requested one request at a time.
//     private void Update()
//     {
//         bool wantActive = scanner != null && scanner.IsScanning;

//         if (wantActive != detectionActive)
//             SetDetectionActive(wantActive);

//         if (!wantActive)
//         {
//             inferencePending = false;
//             return;
//         }

//         if (Time.time < readyTime)
//             return;

//         float sinceLast = Time.time - lastRequestTime;

//         if (inferencePending && sinceLast < responseTimeout)
//             return;

//         if (sinceLast < scanInterval)
//             return;

//         ScanCards();
//     }

//     private void OnCardsDetected(List<BoxData> detections)
//     {
//         Debug.Log($"[CardDetectionManager] Received {detections.Count} detections!");
//         inferencePending = false;

//         detectedCards = new List<BoxData>(detections);

//         // Feed the hand scanner. BoxData's label is used as the class name;
//         // no confidence is read from it, so every box is passed as 1.0.
//         if (scanner != null && scanner.IsScanning)
//         {
//             var results = new List<(string label, float confidence)>(
//                 detectedCards.Count
//             );

//             foreach (var card in detectedCards)
//                 results.Add((card.label, 1f));

//             scanner.ReportDetections(results);
//         }
//     }

//     public List<BoxData> GetDetectedCards()
//     {
//         return new List<BoxData>(detectedCards);
//     }

//     public List<string> GetDetectedCardLabels()
//     {
//         List<string> labels = new List<string>();

//         foreach (var card in detectedCards)
//         {
//             labels.Add(card.label);
//         }

//         return labels;
//     }

//     public void SetDetectionActive(bool active)
//     {
//         detectionActive = active;
//         inferencePending = false;

//         if (active)
//             readyTime = Time.time + startupDelay;

//         if (detectionAgent == null)
//             return;

//         // If this manager shares a GameObject with the agent, deactivating
//         // the object would stop this script, so only toggle the component.
//         if (detectionAgent.gameObject != gameObject)
//             detectionAgent.gameObject.SetActive(active);
//         else
//             Debug.LogWarning(
//                 "CardDetectionManager shares a GameObject with the detection agent. " +
//                 "Move it to an always-active object so detection can be switched off."
//             );

//         detectionAgent.enabled = active;
//     }

//     private void ScanCards()
//     {
//         Debug.Log("[CardDetectionManager] Calling object detection inference!");

//         inferencePending = true;
//         lastRequestTime = Time.time;
//         detectionAgent.CallInference();
//     }
// }



using UnityEngine;
using System.Collections.Generic;
using Meta.XR.BuildingBlocks.AIBlocks;

public class CardDetectionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ObjectDetectionAgent detectionAgent;
    [SerializeField] private CardHandScanner scanner;
    [SerializeField] private CardRecognizer cardRecognizer;

    [Header("Scan loop")]
    [SerializeField] private float scanInterval = 0.2f;
    [SerializeField] private float responseTimeout = 3f;

    [Header("Detection power")]
    [SerializeField] private float startupDelay = 1f;

    [Header("Play detection")]
    [Tooltip("Consecutive detections required before playing a card.")]
    [SerializeField] private int requiredStablePlayFrames = 3;

    [Tooltip("Empty detection responses required before another card can be played.")]
    [SerializeField] private int requiredEmptyFrames = 2;

    private Suit lastSubmittedSuit;
    private int lastSubmittedRank;
    private int lastCardMissingFrames;

    private bool playArmed;

    private List<BoxData> detectedCards = new List<BoxData>();

    private bool inferencePending;
    private bool detectionActive;
    private bool playDetectionEnabled;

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
    }

    private void OnEnable()
    {
        if (detectionAgent != null)
        {
            detectionAgent.OnDetectionResponseReceived
                .AddListener(OnCardsDetected);
        }
    }

    private void OnDisable()
    {
        if (detectionAgent != null)
        {
            detectionAgent.OnDetectionResponseReceived
                .RemoveListener(OnCardsDetected);
        }

        inferencePending = false;
    }

    private void Update()
    {
        bool handScanActive = scanner != null && scanner.IsScanning;

        bool wantActive = handScanActive || playDetectionEnabled;

        if (wantActive != detectionActive)
            SetDetectionActive(wantActive);

        if (!wantActive)
        {
            inferencePending = false;
            return;
        }

        if (Time.time < readyTime)
            return;

        float sinceLast = Time.time - lastRequestTime;

        if (inferencePending && sinceLast < responseTimeout)
            return;

        if (sinceLast < scanInterval)
            return;

        ScanCards();
    }

    private void OnCardsDetected(List<BoxData> detections)
    {
        if (detections == null)
            detections = new List<BoxData>();

        Debug.Log(
            $"[CardDetectionManager] Received {detections.Count} detections!"
        );

        inferencePending = false;
        detectedCards = new List<BoxData>(detections);

        Debug.Log(
            $"[CardDetectionManager] Mode: " +
            $"HandScan={scanner != null && scanner.IsScanning}, " +
            $"PlayMode={playDetectionEnabled}"
        );

        foreach (var card in detectedCards)
        {
            Debug.Log(
                $"[CardDetectionManager] Detected label: '{card.label}'"
            );
        }

        // Initial hand scanning.
        if (scanner != null && scanner.IsScanning)
        {
            var results =
                new List<(string label, float confidence)>();

            foreach (var card in detectedCards)
                results.Add((card.label, 1f));

            scanner.ReportDetections(results);
            return;
        }

        // In-match card recognition.
        if (playDetectionEnabled)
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
                if (CardHandScanner.ParseLabel(
                        box.label,
                        out Suit suit,
                        out int rank) &&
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

                Debug.Log(
                    $"[CardDetectionManager] Previous card still visible: " +
                    $"{lastSubmittedSuit} {lastSubmittedRank}"
                );

                return;
            }

            // The previously played card is no longer detected.
            lastCardMissingFrames++;

            Debug.Log(
                $"[CardDetectionManager] Previous card missing: " +
                $"{lastCardMissingFrames}/{requiredEmptyFrames}"
            );

            if (lastCardMissingFrames >= requiredEmptyFrames)
            {
                cardAlreadySubmitted = false;
                lastCardMissingFrames = 0;
                candidateFrames = 0;

                cardRecognizer?.OnCardLost();

                Debug.Log(
                    "[CardDetectionManager] Previous card removed. " +
                    "Ready for the next card!"
                );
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
            if (CardHandScanner.ParseLabel(
                    box.label,
                    out Suit suit,
                    out int rank) &&
                (rank == 2 || rank == 4 || rank == 6 || rank == 8))
            {
                detectedSuit = suit;
                detectedRank = rank;
                foundValidCard = true;
                break;
            }
        }

        // No valid card detected.
        if (!foundValidCard)
        {
            candidateFrames = 0;
            emptyFrames++;

            // if (!playArmed && emptyFrames >= requiredEmptyFrames)
            // {
            //     playArmed = true;

            //     Debug.Log(
            //         "[CardDetectionManager] Camera clear. Ready to play!"
            //     );
            // }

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

        Debug.Log(
            $"[CardDetectionManager] Candidate: {detectedSuit} " +
            $"{detectedRank}, Stable={candidateFrames}/" +
            $"{requiredStablePlayFrames}"
        );

        if (candidateFrames >= requiredStablePlayFrames)
        {
            lastSubmittedSuit = detectedSuit;
            lastSubmittedRank = detectedRank;

            cardAlreadySubmitted = true;
            lastCardMissingFrames = 0;
            candidateFrames = 0;

            Debug.Log(
                $"[CardDetectionManager] SUBMITTING: " +
                $"{detectedSuit} {detectedRank}"
            );

            if (cardRecognizer != null)
            {
                cardRecognizer.OnCardDetected(
                    detectedSuit,
                    detectedRank
                );
            }
            else
            {
                Debug.LogError(
                    "[CardDetectionManager] CardRecognizer is missing!"
                );
            }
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

        Debug.Log(
            $"[CardDetectionManager] Play detection: {active}, " +
            $"Armed: {playArmed}"
        );
    }

    public List<BoxData> GetDetectedCards()
    {
        return new List<BoxData>(detectedCards);
    }

    public List<string> GetDetectedCardLabels()
    {
        List<string> labels = new List<string>();

        foreach (var card in detectedCards)
            labels.Add(card.label);

        return labels;
    }

    private void SetDetectionActive(bool active)
    {
        detectionActive = active;
        inferencePending = false;

        if (active)
            readyTime = Time.time + startupDelay;

        if (detectionAgent == null)
            return;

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

        Debug.Log(
            "[CardDetectionManager] Calling object detection inference!"
        );

        inferencePending = true;
        lastRequestTime = Time.time;

        detectionAgent.CallInference();
    }
}
