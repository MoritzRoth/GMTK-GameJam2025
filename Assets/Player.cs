using System.Collections.Generic;
using UnityEngine;

using MyTime = LoopMngr.MyTime;

public class Player : CmdEntity {

    public enum State {
        Controlled,
        Replay,
        OutOfCommands,
        Dead
    }

    // general
    [HideInInspector]
    public State state;
    List<Cmd> cmdList;
    List<Cmd> liveCmds;

    // replay specific
    int lastCmdIdx;
    float oocTimestamp;

    // control specific
    Dictionary<CmdType, int> activeCmdIdx;
    List<Cmd> newCmds;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start() {
        base.Start();

        cmdList = new List<Cmd>();
        liveCmds = new List<Cmd>();
        newCmds = new List<Cmd>();
        state = State.Controlled;
        
        activeCmdIdx = new Dictionary<CmdType, int>();
    }

    private void Update() {
        switch(state) {
            case State.OutOfCommands:
                float t = Time.unscaledTime - oocTimestamp;
                ol.OutlineColor = Color.Lerp(teamColor(false), teamColor(true), Mathf.Pow(Mathf.Cos(t*2), 2));
                break;
            default:
                if(!mngr.playing) ol.OutlineColor = teamColor(state != State.Dead);
                break;
        }
    }

    // Update is called once per frame
    protected override void FixedUpdate() {
        var time = mngr.getTime();

        switch (state) {
            case State.Dead:
            case State.OutOfCommands:
                break;
            case State.Replay:
                replayStep(time, ref lastCmdIdx);
                break;
            case State.Controlled:
                controlStep(time);
                break;
        }

        base.FixedUpdate();
    }

    void replayStep(MyTime t, ref int cntIdx) {
        int prevCmds = liveCmds.Count;
        for (ref int i = ref cntIdx; i < cmdList.Count && cmdList[i].start <= t.now; ++i) {
            Cmd c = cmdList[i];
            c.begin(this, t);
            liveCmds.Add(c);
        }

        Stack<int> rmIdxs = new Stack<int>();
        for (int i = 0; i < prevCmds; ++i) {
            Cmd c = liveCmds[i];
            if (c.stop > t.now) c.cont(this, t);
            else rmIdxs.Push(i);
        }

        while (rmIdxs.Count > 0) {
            int i = rmIdxs.Pop();
            Cmd c = liveCmds[i];
            c.end(this, t);
            liveCmds.RemoveAt(i);
        }

        if(cntIdx == cmdList.Count && liveCmds.Count == 0) {
            state = State.OutOfCommands;
            oocTimestamp = Time.realtimeSinceStartup;
        }
    }

    void controlStep(MyTime t) {
        newCmds.Clear();

        move(t);
        aim(t);
        manageModifierCmd(t, KeyCode.Mouse0, new ShootCmd(t.now));
        manageModifierCmd(t, KeyCode.LeftShift, new SprintCmd(t.now));

        int prevCmds = liveCmds.Count;
        foreach(Cmd n in newCmds) {
            n.begin(this, t);
            liveCmds.Add(n);
        }
        newCmds.Clear();

        Stack<int> rmIdxs = new Stack<int>();
        for (int i = 0; i < prevCmds; ++i) {
            Cmd c = liveCmds[i];
            if(c.stop > t.now) c.cont(this, t);
            else rmIdxs.Push(i);
        }

        while (rmIdxs.Count > 0) {
            int i = rmIdxs.Pop();
            Cmd c = liveCmds[i];
            c.end(this, t);
            liveCmds.RemoveAt(i);
        }
    }


    void move(MyTime t) {
        Vector3 mDir = buildTargetMoveDirVec();
        if (mDir == Vector3.zero) {
            if (activeCmdIdx.ContainsKey(CmdType.Move)) endMove(t);
        } else {
            if (!activeCmdIdx.ContainsKey(CmdType.Move)) {
                startMove(t, mDir);
            } else {
                MoveCmd c = (MoveCmd)cmdList[activeCmdIdx[CmdType.Move]];
                if (c.dir != mDir) {
                    endMove(t);
                    startMove(t, mDir);
                }
            }
        }



    }
    void startMove(MyTime t, Vector3 dir) {
        activeCmdIdx[CmdType.Move] = cmdList.Count;
        MoveCmd cmd = new MoveCmd(t.now, dir);
        cmdList.Add(cmd);
        newCmds.Add(cmd);
    }
    void endMove(MyTime t) {
        int idx = activeCmdIdx[CmdType.Move];
        cmdList[idx].stop = t.now;
        activeCmdIdx.Remove(CmdType.Move);
    }

    Vector3 buildTargetMoveDirVec() {
        Vector3 moveDir = new Vector3();
        if (Input.GetKey(KeyCode.W)) {
            moveDir += Vector3.up;
        }
        if (Input.GetKey(KeyCode.S)) {
            moveDir += Vector3.down;
        }
        if (Input.GetKey(KeyCode.A)) {
            moveDir += Vector3.left;
        }
        if (Input.GetKey(KeyCode.D)) {
            moveDir += Vector3.right;
        }

        return moveDir.normalized;
    }

    void aim(MyTime t) {
        AimCmd c = buildAimCmd(t);
        if (c == null) {
            return;
        }

        if (!activeCmdIdx.ContainsKey(CmdType.Aim)) {
            activeCmdIdx[CmdType.Aim] = cmdList.Count;
            cmdList.Add(c);
            newCmds.Add(c);
            return;
        }

        AimCmd oldCmd = (AimCmd)cmdList[activeCmdIdx[CmdType.Aim]];
        if (c.isSame(oldCmd)) {
            return;
        }

        cmdList[activeCmdIdx[CmdType.Aim]].stop = t.now;
        activeCmdIdx[CmdType.Aim] = cmdList.Count;
        cmdList.Add(c);
        newCmds.Add(c);
    }

    AimCmd buildAimCmd(MyTime t) {
        RaycastHit hitInfo;
        if (Input.mousePosition == null) {
            return null;
        }
        Ray r = Camera.main.ScreenPointToRay(Input.mousePosition);
        bool hit = Physics.Raycast(r, out hitInfo);

        if (hit) {
            Vector3 pos = hitInfo.point;
            Vector3 dir = (pos - rb.position).normalized;
            GameObject target = hitInfo.collider.gameObject;
            return new AimCmd(t.now, pos, dir, target);
        }
        return null;
    }

    void manageModifierCmd<T>(MyTime t, KeyCode kc, T cmd) where T : Cmd {
        bool active = Input.GetKey(kc) && (kc != KeyCode.Mouse0 || !mngr.pointerOnUi);
        bool wasActive = activeCmdIdx.ContainsKey(cmd.cmdType());

        if(wasActive) {
            if(!active) {
                int idx = activeCmdIdx[cmd.cmdType()];
                cmdList[idx].stop = t.now;
                activeCmdIdx.Remove(cmd.cmdType());
            }
        }else {
            if(active) {
                activeCmdIdx[cmd.cmdType()] = cmdList.Count;
                cmdList.Add(cmd);
                newCmds.Add(cmd);
            }
        }
    }

    public override void reset() {
        base.reset();

        if (state == State.Controlled) stopLiveActions();
        activeCmdIdx.Clear();
        liveCmds.Clear();
        lastCmdIdx = 0;

        state = State.Replay;
    }

    void stopLiveActions() {
        MyTime t = mngr.getTime();
        foreach (Cmd lc in liveCmds) {
            lc.stop = t.now;
        }
        activeCmdIdx.Clear();
        liveCmds.Clear();
    }

    public void deselected() {
        if(state == State.Controlled) {
            stopLiveActions();
            state = State.OutOfCommands;
            oocTimestamp = Time.unscaledTime;
        }
    }

    public void startOverwritingCmds() {
        stopLiveActions();
        state = State.Controlled;
        for(int i = cmdList.Count - 1; i > lastCmdIdx; i--) {  // maybe off by one error
            cmdList.RemoveAt(i);
        }
    }

    protected override void die() {
        base.die();
        if(state == State.Controlled) {
            stopLiveActions();
            mngr.controlledActorDied();
        }
        state = State.Dead;
    }
    protected override Color teamColor(bool alive) {
        float aliveBlend = alive ? 1 : 0.5f;
        float activeBlend = this == mngr.activePlayer ? 1.0f
                    : this == mngr.hoveredPlayer ? 0.3f
                    : 0f;

        Color activeColor = Color.Lerp(Color.black, Color.white, aliveBlend);
        Color baseCol = Color.Lerp(Color.black, new Color(0.277f, 1, 1), aliveBlend);
        return Color.Lerp(baseCol, activeColor, activeBlend);
    }

    public override string getDesc() {
        string prefix = "";
        string name = "Agent";
        switch (state) {
            case State.Controlled:
                prefix = "Active";
                break;
            case State.Replay:
                break;
            case State.OutOfCommands:
                prefix = "Planless";
                break;
            case State.Dead:
                prefix = "Dead";
                break;
        }
        return (prefix == "" ? "" : (prefix + " ")) + name;
    }
}
