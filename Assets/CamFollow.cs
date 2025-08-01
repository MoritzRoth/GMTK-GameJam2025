using UnityEngine;

public class CamFollow : MonoBehaviour
{
    public Transform target;
    public float lerpSpeed;

    // Update is called once per frame
    void Update()
    {
        float blend = Mathf.Pow(0.5f, Time.deltaTime * lerpSpeed);
        transform.position = Vector3.Lerp(target.position, transform.position, blend);
    }
}
