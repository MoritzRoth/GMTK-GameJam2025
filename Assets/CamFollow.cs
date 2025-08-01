using UnityEngine;

using MyTime = LoopMngr.MyTime;

public class CamFollow : MonoBehaviour
{
    public Transform target;
    public float lerpSpeed;
    public LoopMngr mngr;

    float lastFrame = 0;

    // Update is called once per frame
    void Update()
    {
        float t = Time.unscaledTime;
        float customDt = t - lastFrame;

        if (!mngr.playing) {
            float blend = Mathf.Pow(0.5f, customDt * lerpSpeed);
            transform.position = Vector3.Lerp(target.position, transform.position, blend);
        }

        lastFrame = t;
    }

    private void FixedUpdate() {
        if (mngr.playing) {
            MyTime t = mngr.getTime();
            float blend = Mathf.Pow(0.5f, t.delta * lerpSpeed);
            transform.position = Vector3.Lerp(target.position, transform.position, blend);
        }
    }
}
