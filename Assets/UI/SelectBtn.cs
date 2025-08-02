using UnityEngine;
using UnityEngine.UI;

public class SelectBtn : MonoBehaviour
{
    enum State {
        Hidden,
        Enabled,
        Selected
    }

    public LoopMngr mngr;
    public Sprite spriteSelected;
    public Sprite spriteEnabled;
    Image img;
    Button btn;
    State prevState;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        img = GetComponent<Image>();
        btn = GetComponent<Button>();
        setState(findState());
    }

    // Update is called once per frame
    void Update()
    {
        State newState = findState();
        if (newState != prevState) setState(newState);
    }

    State findState() {
        if (mngr.playing) return State.Hidden;
        return mngr.activeTool == LoopMngr.Tool.Select ? State.Selected : State.Enabled;
    }

    void setState(State newState) {
        img.enabled = newState != State.Hidden;
        btn.enabled = newState != State.Hidden;

        switch (newState) {
            case State.Enabled:
                img.sprite = spriteEnabled;
                break;
            case State.Selected:
                img.sprite = spriteSelected;
                break;
        }
        prevState = newState;
    }
}
