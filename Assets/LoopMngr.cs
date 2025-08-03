using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;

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
    List<Enemy> enemies;
    List<CmdEntity> hostages;
    int deadEnemies = 0;
    int deadHostages = 0;
    int agentCnt = 0;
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

    public Transform winScreen;
    float sceneStart;

    public Transform agentPreview;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake() {
        sceneStart = Time.unscaledTime;
        players = new List<CmdEntity>();
        weapons = new List<Weapon>();
        bullets = new List<BaseBullet>();

        enemies = new List<Enemy>();
        hostages = new List<CmdEntity>();

        winScreen.gameObject.SetActive(false);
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

        if((playing || activeTool == Tool.Select) && agentPreview.gameObject.activeSelf) {
            agentPreview.gameObject.SetActive(false);
        }
    }

    void pauseCtls() {

        // keyboard ctls

        if (Input.GetKeyDown(KeyCode.R) && activePlayer != null) {
            agentCnt--;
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
        LayerMask msk = activeTool == Tool.Select ? LayerMask.GetMask("Actor") : LayerMask.GetMask("Spawnable", "Default");
        bool hit = Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out hitInfo,float.MaxValue, msk);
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
                if (hitInfo.collider.gameObject.layer != LayerMask.NameToLayer("Spawnable")) {
                    agentPreview.gameObject.SetActive(false);
                    break;
                }
                agentPreview.gameObject.SetActive(true);
                agentPreview.position = hitInfo.point;

                // todo vis
                if (!click) break;

                // cleanup previous active player
                if (activePlayer != null && activePlayer.state == Player.State.Controlled) {
                    activePlayer.deselected();
                }

                // spawn new active player
                agentCnt++;
                Player player = Instantiate(playerPrefab, pos, Quaternion.identity).GetComponent<Player>();
                player.mngr = this;
                activePlayer = player;
                Transform wpnSlot = player.transform.Find("WpnSlot");
                Weapon wpn = Instantiate(weaponSelection[Random.Range(0, weaponSelection.Length)], wpnSlot).GetComponent<Weapon>();
                player.weapon = wpn;
                activeTool = Tool.Select;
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
        winScreen.gameObject.SetActive(false);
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
        winScreen.gameObject.SetActive(false);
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
        deadEnemies = 0;
        deadHostages = 0;
        pause();
    }

    public void reportDeath(CmdEntity e) {
        if(e.GetType() == typeof(CmdEntity)) {
            deadHostages++;
            return;
        }
        if(e is Enemy) {
            deadEnemies++;
            if(deadEnemies == enemies.Count && deadHostages == 0) {
                pause();
                showWinScreen();
            }
            return;
        }
        if(e is Player) {
            Player p = e as Player;
            if (p.state == Player.State.Controlled) {
                pause();
                selectTool();
            }
        }
    }

    public void restart() {
        StartCoroutine(reloadScene());
    }

    // https://discussions.unity.com/t/solved-fully-reset-current-scene/727611/13
    private System.Collections.IEnumerator reloadScene() {
        /*if (NetworkManager.singleton != null) {
            Destroy(NetworkManager.singleton.gameObject);
        }*/

        // Unload the current scene
        int sceneId = SceneManager.GetActiveScene().buildIndex;
        yield return SceneManager.UnloadSceneAsync(SceneManager.GetActiveScene().name);

        yield return Resources.UnloadUnusedAssets();
        // Load the main scene again
        yield return SceneManager.LoadSceneAsync(sceneId);
    }

    public MyTime getTime() {
        return time;
    }

    public void register(CmdEntity p) {
        players.Add(p);
        if (p.GetType() == typeof(CmdEntity)) hostages.Add(p);
        if (p is Enemy) enemies.Add(p as Enemy);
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

    void showWinScreen() {
        winScreen.gameObject.SetActive(true);
        var text = winScreen.GetChild(0).GetComponent<TMP_Text>();
        text.text = string.Format("Success\n\n\nBreach time: {0}s\nPlanning Time:{1}s\nAgents Used:{2}",(int)time.now, (int)(Time.unscaledTime - sceneStart), agentCnt);
    }
}
