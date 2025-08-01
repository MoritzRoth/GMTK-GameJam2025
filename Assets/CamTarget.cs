using UnityEngine;
using VectorSwizzle;
public class CamTarget : MonoBehaviour
{
    public Transform focus;
    public float dist = 15;
    public float cursorInfluence = 0.5f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(focus == null) return;
        
        RaycastHit hitInfo;
        bool hit = Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hitInfo);
        if(hit) {
            Vector2 xzPos = Vector2.Lerp(focus.position.xy(), hitInfo.point.xy(), cursorInfluence);
            transform.position = new Vector3(xzPos.x, xzPos.y, focus.position.z - dist);
        }
    }
}
