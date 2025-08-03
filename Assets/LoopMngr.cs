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

    public enum Tool {
        Select,
        Spawn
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
    [HideInInspector]
    public Player activePlayer;
    [HideInInspector]
    public CmdEntity hoveredPlayer;

    int uiLayer;
    [HideInInspector]
    public bool pointerOnUi = true;

    [HideInInspector]
    public Tool activeTool = Tool.Spawn;
    [HideInInspector]
    public int spawnId = 0;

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
            if(playing) pause();
            else play();
        }
        if (Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Plus) || Input.GetKeyDown(KeyCode.KeypadPlus)) reset();

        hoveredPlayer = null;
        if(!playing) {
            pauseCtls();
        }
        
    }

    void pauseCtls() {

        // keyboard ctls

        if (Input.GetKeyDown(KeyCode.R) && activePlayer != null) {
            players.Remove(activePlayer);
            Destroy(activePlayer.gameObject);
            activePlayer = null;
            reset();
            return;
        }

        if(Input.GetKeyDown(KeyCode.Q)) {
            if (activePlayer.state != Player.State.Dead && activePlayer.state != Player.State.Controlled) activePlayer.startOverwritingCmds();
        }

        // cursor ctls
        RaycastHit hitInfo;
        bool hit = Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hitInfo);
        if (!hit) return;

        bool click = Input.GetKeyDown(KeyCode.Mouse0) && !pointerOnUi;

        switch (activeTool) {
            case Tool.Select:
                var e = hitInfo.collider.GetComponent<CmdEntity>();
                if (e == null) break;
                hoveredPlayer = e;

                var p = e as Player;
                if (p == null) break;
                if (click) {
                    if (activePlayer != null) activePlayer.deselected();
                    activePlayer = p;
                }
                
                break;
            case Tool.Spawn:
                if (time.now != 0) break;
                Vector3 pos = hitInfo.point + Vector3.back * playerPrefab.GetComponent<CapsuleCollider>().radius;
                // todo vis
                if (!click) break;

                Player player = Instantiate(playerPrefab, pos, Quaternion.identity).GetComponent<Player>();
                player.mngr = this;
                activePlayer = player;
                Transform wpnSlot = player.transform.Find("WpnSlot");
                Weapon wpn = Instantiate(weaponSelection[Random.Range(0, weaponSelection.Length)], wpnSlot).GetComponent<Weapon>();
                player.weapon = wpn;
                play();
                break;
        }
    }

    // Update is called once per frame
    void FixedUpdate() {
        if (playing) {
            time.now += time.delta;
        }
    }

    void play() {
        
        playing = true;
        Time.timeScale = 1;
        Time.fixedDeltaTime = standardDeltaTime;
        time.delta = standardDeltaTime;

        if (activePlayer != null) {
            camTargetCtl.focus = activePlayer.transform;
            camTargetCtl.dist = actionCamDist;
        }

        foreach(var p in players) {
            p.onContinue();
        }
    }

    public void pause() {
        playing = false;
        Time.timeScale = 0;
        Time.fixedDeltaTime = 0;
        time.delta = 0;

        camTargetCtl.focus = lvlRoot;
        camTargetCtl.dist = overviewCamDist;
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

    public void controlledActorDied() {
        pause();
        selectTool();
    }


    //Gets all event system raycast results of current mouse or touch position.
    static List<RaycastResult> GetEventSystemRaycastResults() {
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = Input.mousePosition;
        List<RaycastResult> raysastResults = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, raysastResults);
        return raysastResults;
    }


    public void togglePlayPause() {
        if (playing) pause();
        else play();
    }

    public void selectTool() {
        activeTool = Tool.Select;
    }

    public void selectSpawnId(int id) {
        activeTool = Tool.Spawn;
        spawnId = id;
    }
}
