using System.Collections.Generic;
using UnityEngine;

using MyTime = LoopMngr.MyTime;

public class Player : MonoBehaviour {

    class Cmd {
        public Cmd(float s) {
            start = s;
        }
        public float start;
        public float stop;

        public virtual void begin(Player p, MyTime t) { }
        public virtual void cont(Player p, MyTime t) { }
        public virtual void end(Player p, MyTime t) { }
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
    }

    enum State {
        Controlled,
        Replay,
        Dead
    }

    // stats
    public float moveAccel = 1;
    public float moveSpeed = 1;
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

    // replay specific
    int lastCmdIdx;
    List<Cmd> liveCmds;

    // control specific
    int activeMoveCmdIdx = -1;
    int activeAimCmdIdx = -1;
    int activeShootCmdIdx = -1;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        rb = GetComponent<Rigidbody>();
        cmdList = new List<Cmd>();
        liveCmds = new List<Cmd>();
        state = State.Controlled;
        spawnPt = rb.position;
        spawnRot = rb.rotation;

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
        for (ref int i = ref cntIdx; i < cmdList.Count && cmdList[i].start <= t.now; ++i) {
            Cmd c = cmdList[i];
            c.begin(this, t);
            liveCmds.Add(c);
        }

        Stack<int> rmIdxs = new Stack<int>();
        for (int i = 0; i < liveCmds.Count; ++i) {
            Cmd c = liveCmds[i];
            if (c.stop <= t.now) {
                rmIdxs.Push(i);
                continue;
            }
            c.cont(this, t);
        }

        while (rmIdxs.Count > 0) {
            int i = rmIdxs.Pop();
            Cmd c = liveCmds[i];
            c.end(this, t);
            liveCmds.RemoveAt(i);
        }
    }

    void controlStep(MyTime t) {
        move(t);
        aim(t);
        shoot(t);
    }


    void move(MyTime t) {
        Vector3 mDir = buildTargetMoveDirVec();
        if (mDir == Vector3.zero) {
            if (activeMoveCmdIdx != -1) endMove(t);
        } else {
            if (activeMoveCmdIdx == -1) {
                startMove(t, mDir);
            } else {
                MoveCmd c = (MoveCmd)cmdList[activeMoveCmdIdx];
                if (c.dir == mDir) {
                    c.cont(this, t);
                } else {
                    endMove(t);
                    startMove(t, mDir);
                }
            }
        }
    }
    void startMove(MyTime t, Vector3 dir) {
        activeMoveCmdIdx = cmdList.Count;
        cmdList.Add(new MoveCmd(t.now, dir));
        cmdList[activeMoveCmdIdx].begin(this, t);
    }
    void endMove(MyTime t) {
        cmdList[activeMoveCmdIdx].stop = t.now;
        cmdList[activeMoveCmdIdx].end(this, t);
        activeMoveCmdIdx = -1;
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
            if (activeAimCmdIdx != -1) cmdList[activeAimCmdIdx].cont(this, t);
            return;
        }

        if (activeAimCmdIdx == -1) {
            activeAimCmdIdx = cmdList.Count;
            c.begin(this, t);
            cmdList.Add(c);
            return;
        }

        AimCmd oldCmd = (AimCmd)cmdList[activeAimCmdIdx];
        if (c.isSame(oldCmd)) {
            oldCmd.cont(this, t);
            return;
        }

        oldCmd.end(this, t);
        c.begin(this, t);

        cmdList[activeAimCmdIdx].stop = t.now;
        activeAimCmdIdx = cmdList.Count;
        cmdList.Add(c);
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

    void shoot(MyTime t) {
        bool shoot = Input.GetKey(KeyCode.Mouse0);
        bool wasShooting = activeShootCmdIdx != -1;

        if(wasShooting) {
            if(shoot) {
                cmdList[activeShootCmdIdx].cont(this, t);
            }else {
                cmdList[activeShootCmdIdx].stop = t.now;
                cmdList[activeShootCmdIdx].end(this, t);
                activeShootCmdIdx = -1;
            }
        }else {
            if(shoot) {
                ShootCmd c = new ShootCmd(t.now);
                c.begin(this, t);
                activeShootCmdIdx = cmdList.Count;
                cmdList.Add(c);
            }
        }
    }

    void applyDrag(MyTime t) {
        if (rb.linearVelocity.sqrMagnitude > moveSpeed * moveSpeed) rb.linearVelocity *= moveSpeed / rb.linearVelocity.magnitude;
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

        activeMoveCmdIdx = -1;
        activeAimCmdIdx = -1;
        activeShootCmdIdx = -1;
        liveCmds.Clear();
        lastCmdIdx = 0;
    }
}
