using System.Collections.Generic;
using UnityEngine;

using MyTime = LoopMngr.MyTime;

public class Player : MonoBehaviour {

    abstract class Cmd {
        public Cmd(float s) {
            start = s;
            stop = float.MaxValue;
        }
        public float start;
        public float stop;

        public virtual void begin(Player p, MyTime t) { }
        public virtual void cont(Player p, MyTime t) { }
        public virtual void end(Player p, MyTime t) { }

        public abstract CmdType cmdType();
    }
    class MoveCmd : Cmd {
        public MoveCmd(float s, Vector3 moveDir) : base(s) {
            dir = moveDir;
        }
        public Vector3 dir;

        public override void begin(Player p, MyTime t) {
            base.begin(p, t);
            cont(p, t);
        }
        public override void cont(Player p, MyTime t) {
            base.cont(p, t);
            p.rb.AddForce(dir * t.delta * p.moveAccel, ForceMode.Impulse);
            p.movedThisFrame = true;
        }

        public override CmdType cmdType() {return CmdType.Move;}
    }

    class AimCmd : Cmd {
        public AimCmd(float s, Vector3 pos, Vector3 dir, GameObject target) : base(s) {
            this.pos = pos;
            this.dir = dir;
            this.target = target;
        }

        public Vector3 dir;
        public Vector3 pos;
        public GameObject target;

        public override void begin(Player p, MyTime t) {
            base.begin(p, t);
            cont(p, t);
        }

        public override void cont(Player p, MyTime t) {
            base.cont(p, t);
            p.rb.MoveRotation(Quaternion.LookRotation(Vector3.Scale(dir, new Vector3(1, 1, 0).normalized), Vector3.back));
        }

        public bool isSame(AimCmd other) {
            return pos == other.pos && dir == other.dir && target == other.target; // disregard start & end of base class
        }

        public override CmdType cmdType() { return CmdType.Aim; }
    }

    class ShootCmd : Cmd {
        public ShootCmd(float s) : base(s) {}
        public override void begin(Player p, MyTime t) {
            base.begin(p, t);
            if (p.weapon != null) p.weapon.shootBegin(p, t);
        }

        public override void cont(Player p, MyTime t) {
            base.cont(p, t);
            if (p.weapon != null) p.weapon.shootCont(p, t);
        }
        public override CmdType cmdType() { return CmdType.Shoot; }

    }

    class SprintCmd :Cmd {
        public SprintCmd(float s) : base(s) { }

        public override void begin(Player p, MyTime t) {
            base.begin(p, t);
            p.currentMoveSpeed = p.sprintSpeed;
        }

        public override void end(Player p, MyTime t) {
            base.begin(p, t);
            p.currentMoveSpeed = p.moveSpeed;
        }

        public override CmdType cmdType() { return CmdType.Sprint; }
    }

    enum State {
        Controlled,
        Replay,
        Dead
    }

    enum CmdType {
        Move,
        Aim,
        Shoot,
        Sprint
    };

    // stats
    public float moveAccel = 1;
    public float moveSpeed = 1;
    public float sprintSpeed = 1.5f;
    public float drag = 5;

    public LoopMngr mngr;
    public Weapon weapon;


    // initial
    Vector3 spawnPt;
    Quaternion spawnRot;

    // general
    State state;
    [HideInInspector]
    public Rigidbody rb;
    List<Cmd> cmdList;
    bool movedThisFrame = false;
    float currentMoveSpeed;
    List<Cmd> liveCmds;

    // replay specific
    int lastCmdIdx;

    // control specific
    Dictionary<CmdType, int> activeCmdIdx;
    List<Cmd> newCmds;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        rb = GetComponent<Rigidbody>();
        cmdList = new List<Cmd>();
        liveCmds = new List<Cmd>();
        newCmds = new List<Cmd>();
        state = State.Controlled;
        spawnPt = rb.position;
        spawnRot = rb.rotation;
        currentMoveSpeed = moveSpeed;
        activeCmdIdx = new Dictionary<CmdType, int>();

        mngr.register(this);
        weapon.register(mngr);
    }

    // Update is called once per frame
    void FixedUpdate() {
        var time = mngr.getTime();
        movedThisFrame = false;

        switch (state) {
            case State.Dead:
                break;
            case State.Replay:
                replayStep(time, ref lastCmdIdx);
                break;
            case State.Controlled:
                controlStep(time);
                break;
        }
        applyDrag(time);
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
        bool active = Input.GetKey(kc);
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

    void applyDrag(MyTime t) {
        if (rb.linearVelocity.sqrMagnitude > currentMoveSpeed * currentMoveSpeed) rb.linearVelocity *= currentMoveSpeed / rb.linearVelocity.magnitude;
        if (movedThisFrame || rb.linearVelocity == Vector3.zero) return;
        Vector3 change = -rb.linearVelocity.normalized * t.delta * drag;
        if (change.sqrMagnitude > rb.linearVelocity.sqrMagnitude) {
            rb.linearVelocity = Vector3.zero;
            return;
        }
        rb.AddForce(-rb.linearVelocity.normalized * t.delta * drag, ForceMode.VelocityChange);
    }

    public void reset() {
        state = State.Replay;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = spawnPt;
        rb.rotation = spawnRot;

        MyTime t = mngr.getTime();
        foreach(Cmd lc in liveCmds) {
            lc.stop = t.now;
        }
        activeCmdIdx.Clear();
        liveCmds.Clear();
        lastCmdIdx = 0;
        currentMoveSpeed = moveSpeed;
    }
}
