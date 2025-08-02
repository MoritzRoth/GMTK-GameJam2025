using UnityEngine;
using UnityEngine.UI;
public class SpawnBtn : MonoBehaviour
{
    enum State {
        Hidden,
        Disabled,
        Enabled,
        Selected
    }
    public LoopMngr mngr;
    public int spawnId;
    public Sprite spriteSelected;
    public Sprite spriteEnabled;
    public Sprite spriteDisabled;
    Image img;
    Button btn;
    State prevState;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        img = GetComponent<Image>();
        btn = GetComponent<Button>();
        btn.onClick.AddListener(() => { mngr.selectSpawnId(spawnId);});
        setState(findState());
    }

    // Update is called once per frame
    void Update()
    {
        State state = findState();
        if(state != prevState) {
            setState(state);
        }
    }

    State findState() {
        if (mngr.playing) return State.Hidden;
        if (mngr.getTime().now > 0) return State.Disabled;
        return mngr.activeTool == LoopMngr.Tool.Spawn && mngr.spawnId == spawnId 
            ? State.Selected 
            : State.Enabled;
    }

    void setState(State newState) {
        btn.interactable = newState != State.Disabled;
        img.enabled = newState != State.Hidden;
        btn.enabled = newState != State.Hidden;

        switch(newState) {
            case State.Disabled:
                img.sprite = spriteDisabled;
                break;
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
