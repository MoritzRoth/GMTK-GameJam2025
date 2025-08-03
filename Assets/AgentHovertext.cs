using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AgentHovertext : MonoBehaviour
{

    public LoopMngr mngr;
    CmdEntity lastHover;
    GameObject lastGO;

    RectTransform rT;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        hideAll();

        rT = (RectTransform)GetComponentInParent<Canvas>().transform;
    }

    // Update is called once per frame
    void Update()
    {
        if(mngr.hoveredPlayer == null) {
            if(lastHover != null) {
                hideAll();
                lastHover = null;
            }
            return;
        }
        CmdEntity hover = mngr.hoveredPlayer;
        GameObject go = fetchAppropriate(hover);    // select correct elem
        go.SetActive(true);

        // set position
        
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rT,
            Camera.main.WorldToScreenPoint(hover.transform.position),
            null,
            out var CanvasPoint
        );
        transform.localPosition = new Vector3(CanvasPoint.x, CanvasPoint.y, 0);

        if (hover == lastHover && lastGO == go) return;
        // set text
        var title = go.transform.GetChild(0).GetComponent<TMP_Text>();
        title.text = hover.getDesc();

        lastHover = hover;
        lastGO = go;
    }

    GameObject fetchAppropriate(CmdEntity e) {
        Player p = e as Player;
        if (p == null || mngr.activePlayer != p || p.state == Player.State.Dead) return transform.GetChild(0).gameObject;
        return transform.GetChild(p.state == Player.State.Controlled ? 1 : 2).gameObject;
    }

    void hideAll() {
        for (int i = 0; i < transform.childCount; i++) {
            transform.GetChild(i).gameObject.SetActive(false);
        }
    }
}
