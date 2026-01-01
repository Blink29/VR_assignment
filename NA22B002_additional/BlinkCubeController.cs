using UnityEngine;
using LSL;
using System.Threading.Tasks;

public class BlinkCubeController : MonoBehaviour
{
    private StreamInlet inlet;
    private bool isResolving = false;

    private float cooldown = 1f;
    private float lastBlinkTime = -1f;

    void Start()
    {
        lastBlinkTime = Time.time - cooldown;

        // Start safe async stream resolution
        StartResolvingStream();
    }

    async void StartResolvingStream()
    {
        if (isResolving) return;
        isResolving = true;

        await Task.Delay(1000); // small delay to avoid domain reload crash

        var results = LSL.LSL.resolve_streams();
        foreach (var r in results)
        {
            if (r.name() == "BlinkMarkers")
            {
                inlet = new StreamInlet(r);
                Debug.Log("✔ LSL Stream Found: BlinkMarkers");
            }
        }

        if (inlet == null)
            Debug.Log("❌ LSL stream not found (but no crash)");
    }

    void Update()
    {
        if (inlet == null) return;

        string[] sample = new string[1];
        double ts = inlet.pull_sample(sample, 0.0);

        if (ts > 0 && sample[0] == "blink")
        {
            if (Time.time - lastBlinkTime >= cooldown)
            {
                transform.position += Vector3.right * .5f;
                lastBlinkTime = Time.time;
            }
        }
    }
}

