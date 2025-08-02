using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class LoopMngr : MonoBehaviour {
    public class MyTime {
        public MyTime(float now, float dt) { this.now = now; this.delta = dt; }
        public float now;
        public float delta;
    }

    enum NextUpdateAction {
        None,
        Reset,
        Pause
    }

    public GameObject playerPrefab;
    public GameObject[] weaponSelection;
    public CamTarget camTargetCtl;
    public Transform lvlRoot;
    public float overviewCamDist = 20;
    public float actionCamDist = 15;

    [HideInInspector]
    public List<CmdEntity> players;
    List<Weapon> weapons;
    List<BaseBullet> bullets;
    public bool playing = true;
    MyTime time;
    float standardDeltaTime;

    bool resetNextFixedUpdate = false;
    NextUpdateAction action = NextUpdateAction.None;

    int uiLayer;
    [HideInInspector]
    public bool pointerOnUi = true;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake() {
        players = new List<CmdEntity>();
        weapons = new List<Weapon>();
        bullets = new List<BaseBullet>();


        standardDeltaTime = Time.fixedDeltaTime;
        time = new MyTime(0, 0);
        uiLayer = LayerMask.NameToLayer("UI");
        reset();
    }

    private void Update() {
        pointerOnUi = IsPointerOverUIElement();
        if (Input.GetKeyDown(KeyCode.Space)) {
            if(playing) action = NextUpdateAction.Pause;
            else play();
        }
        if (Input.GetKeyDown(KeyCode.KeypadEnter)) action = NextUpdateAction.Reset;

        if(!playing && time.now == 0) {
            if (!Input.GetKeyDown(KeyCode.Mouse0) || pointerOnUi) return;
            RaycastHit hitInfo;
            bool hit = Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hitInfo);
            if (!hit) return;

            Vector3 pos = hitInfo.point + Vector3.back * playerPrefab.GetComponent<CapsuleCollider>().radius;

            Player player = Instantiate(playerPrefab, pos, Quaternion.identity).GetComponent<Player>();
            player.mngr = this;
            Transform wpnSlot = player.transform.Find("WpnSlot");
            Weapon wpn = Instantiate(weaponSelection[Random.Range(0,weaponSelection.Length)], wpnSlot).GetComponent<Weapon>();
            player.weapon = wpn;
            camTargetCtl.focus = player.transform;
            camTargetCtl.dist = actionCamDist;
            play();
        }
        
    }

    // Update is called once per frame
    void FixedUpdate() {
        if (playing) {
            time.now += time.delta;
        }

        if (resetNextFixedUpdate) {
            resetNextFixedUpdate = false;
            reset();
        }

        switch(action) {
            case NextUpdateAction.Reset:
                reset();
                break;
            case NextUpdateAction.Pause:
                pause();
                break;
        }
        action = NextUpdateAction.None;
    }

    public void togglePlayPause() {
        if(playing)pause();
        else play();
    }

    void play() {
        playing = true;
        Time.timeScale = 1;
        Time.fixedDeltaTime = standardDeltaTime;
        time.delta = standardDeltaTime;
    }

    void pause() {
        playing = false;
        Time.timeScale = 0;
        Time.fixedDeltaTime = 0;
        time.delta = 0;
    }

    public void reset() {
        foreach (CmdEntity p in players) {
            p.reset();
        }
        foreach (Weapon w in weapons) {
            w.reset();
        }
        foreach (BaseBullet b in bullets) {
            if (b != null) {
                b.reset();
            }
        }
        bullets.Clear(); // bullets are deleted
        time.now = 0; // dont reset time before elements since they may still want to use it
        camTargetCtl.focus = lvlRoot;
        camTargetCtl.dist = overviewCamDist;
        pause();
    }

    public void restart() {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public MyTime getTime() {
        return time;
    }

    public void register(CmdEntity p) {
        players.Add(p);
    }
    public void register(Weapon w) {
        weapons.Add(w);
    }

    public void register(BaseBullet b) {
        bullets.Add(b);
    }

    bool IsPointerOverUIElement() {
        return IsPointerOverUIElement(GetEventSystemRaycastResults());
    }


    //Returns 'true' if we touched or hovering on Unity UI element.
    private bool IsPointerOverUIElement(List<RaycastResult> eventSystemRaysastResults) {
        for (int index = 0; index < eventSystemRaysastResults.Count; index++) {
            RaycastResult curRaysastResult = eventSystemRaysastResults[index];
            if (curRaysastResult.gameObject.layer == uiLayer)
                return true;
        }
        return false;
    }


    //Gets all event system raycast results of current mouse or touch position.
    static List<RaycastResult> GetEventSystemRaycastResults() {
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = Input.mousePosition;
        List<RaycastResult> raysastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, raysastResults);
        return raysastResults;
    }
}
