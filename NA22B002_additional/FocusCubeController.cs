using UnityEngine;
using LSL;
using System.Threading.Tasks;
using System.Collections.Generic; 

public class FocusCubeController : MonoBehaviour
{
    private StreamInlet inlet;
    private bool isResolving = false;

    // Settings
    [Header("Jump Settings (Slow Motion)")]
    public float jumpHeight = 2.0f; 
    public float jumpSpeed = 2.0f;  
    
    [Header("Transition Speeds")]
    public float scaleSpeed = 0.5f;   
    public float landingSpeed = 1.0f; 
    
    [Header("Size Limits")]
    public Vector3 minScale = new Vector3(1f, 1f, 1f);
    public Vector3 maxScale = new Vector3(3f, 3f, 3f);

    [Header("Signal Smoothing")]
    [Tooltip("How many recent samples to average. Higher = Smoother but more delay.")]
    public int historyLength = 6; 
    private List<int> historyBuffer = new List<int>(); // 1 = Focus, 0 = Relax

    // Internal State
    private string currentState = "Relax"; // Default
    private Vector3 startPosition;

    void Start()
    {
        // Remember where we started so we can land back here
        startPosition = transform.position;

        // Start safe async stream resolution
        StartResolvingStream();
    }

    async void StartResolvingStream()
    {
        if (isResolving) return;
        isResolving = true;

        await Task.Delay(1000); // Small delay for safety

        var results = LSL.LSL.resolve_streams();
        foreach (var r in results)
        {
            // Look for the stream name we defined in Python
            if (r.name() == "FocusMarkers")
            {
                inlet = new StreamInlet(r);
                Debug.Log("✔ LSL Stream Found: FocusMarkers");
            }
        }

        if (inlet == null)
            Debug.Log("❌ FocusMarkers stream not found (waiting...)");
        
        isResolving = false;
    }

    void Update()
    {
        // 1. READ LSL MARKER
        if (inlet != null)
        {
            string[] sample = new string[1];
            double ts = inlet.pull_sample(sample, 0.0); // 0.0 = non-blocking

            if (ts > 0)
            {
                // Add sample to history buffer for smoothing
                int rawValue = (sample[0] == "Focus") ? 1 : 0;
                historyBuffer.Add(rawValue);

                // Keep buffer at fixed size
                if (historyBuffer.Count > historyLength) 
                    historyBuffer.RemoveAt(0);

                // Calculate Average Confidence
                float sum = 0;
                foreach (int val in historyBuffer) sum += val;
                float average = sum / historyBuffer.Count;

                // HYSTERESIS SWITCH (The De-Flicker Logic)
                // Only switch to Focus if > 60% of recent history is Focus
                // Only switch to Relax if < 40% of recent history is Focus
                // This "Grey Zone" (40-60%) prevents rapid flickering
                if (average >= 0.6f) 
                    currentState = "Focus";
                else if (average <= 0.4f) 
                    currentState = "Relax";
            }
        }

        // 2. ACT ON STATE
        if (currentState == "Focus")
        {
            // CONTINUOUS SLOW JUMPING
            float jumpOffset = Mathf.Abs(Mathf.Sin(Time.time * jumpSpeed)) * jumpHeight;
            Vector3 targetPos = startPosition + (Vector3.up * jumpOffset);
            
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 5.0f);

            // GROW SLOWLY
            transform.localScale = Vector3.Lerp(transform.localScale, maxScale, Time.deltaTime * scaleSpeed);
        }
        else // Relax
        {
            // LAND SLOWLY
            transform.position = Vector3.Lerp(transform.position, startPosition, Time.deltaTime * landingSpeed);

            // SHRINK SLOWLY
            transform.localScale = Vector3.Lerp(transform.localScale, minScale, Time.deltaTime * scaleSpeed);
        }
    }
}