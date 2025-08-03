using UnityEngine;

using MyTime = LoopMngr.MyTime;
public class CmdEntity : MonoBehaviour
{
    public enum CmdType {
        Move,
        Aim,
        Shoot,
        Sprint
    };

    public abstract class Cmd {
        public Cmd(float s) {
            start = s;
            stop = float.MaxValue;
        }
        public float start;
        public float stop;

        public virtual void begin(CmdEntity p, MyTime t) { }
        public virtual void cont(CmdEntity p, MyTime t) { }
        public virtual void end(CmdEntity p, MyTime t) { }

        public abstract CmdType cmdType();
    }
    public class MoveCmd : Cmd {
        public MoveCmd(float s, Vector3 moveDir) : base(s) {
            dir = moveDir;
        }
        public Vector3 dir;

        public override void begin(CmdEntity p, MyTime t) {
            base.begin(p, t);
            cont(p, t);
        }
        public override void cont(CmdEntity p, MyTime t) {
            base.cont(p, t);
            p.rb.AddForce(dir * t.delta * p.moveAccel, ForceMode.Impulse);
            p.movedThisFrame = true;
        }

        public override CmdType cmdType() { return CmdType.Move; }
    }

    public class AimCmd : Cmd {
        public AimCmd(float s, Vector3 pos, Vector3 dir, GameObject target) : base(s) {
            this.pos = pos;
            this.dir = dir;
            this.target = target;
        }

        public Vector3 dir;
        public Vector3 pos;
        public GameObject target;

        public override void begin(CmdEntity p, MyTime t) {
            base.begin(p, t);
            cont(p, t);
        }

        public override void cont(CmdEntity p, MyTime t) {
            base.cont(p, t);
            p.transform.rotation = Quaternion.LookRotation(Vector3.Scale(dir, new Vector3(1, 1, 0).normalized), Vector3.back);
        }

        public bool isSame(AimCmd other) {
            return pos == other.pos && dir == other.dir && target == other.target; // disregard start & end of base class
        }

        public override CmdType cmdType() { return CmdType.Aim; }
    }

    public class ShootCmd : Cmd {
        public ShootCmd(float s) : base(s) { }
        public override void begin(CmdEntity p, MyTime t) {
            base.begin(p, t);
            if (p.weapon != null) p.weapon.shootBegin(p, t);
        }

        public override void cont(CmdEntity p, MyTime t) {
            base.cont(p, t);
            if (p.weapon != null) p.weapon.shootCont(p, t);
        }
        public override CmdType cmdType() { return CmdType.Shoot; }

    }

    public class SprintCmd : Cmd {
        public SprintCmd(float s) : base(s) { }

        public override void begin(CmdEntity p, MyTime t) {
            base.begin(p, t);
            p.currentMoveSpeed = p.sprintSpeed;
        }

        public override void end(CmdEntity p, MyTime t) {
            base.begin(p, t);
            p.currentMoveSpeed = p.moveSpeed;
        }

        public override CmdType cmdType() { return CmdType.Sprint; }
    }

    // stats
    public float moveAccel = 1;
    public float moveSpeed = 1;
    public float sprintSpeed = 1.5f;
    public float drag = 5;
    public float startHealth = 100f;

    public LoopMngr mngr;
    public Weapon weapon;

    [HideInInspector]
    public Rigidbody rb;
    protected Outline ol;

    bool movedThisFrame = false;
    float currentMoveSpeed;
    protected float health;
    float lastHealth;

    // initial
    Vector3 spawnPt;
    Quaternion spawnRot;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected virtual void Start()
    {
        rb = GetComponent<Rigidbody>();
        spawnPt = rb.position;
        spawnRot = rb.rotation;
        currentMoveSpeed = moveSpeed;
        health = startHealth;
        lastHealth = health;

        ol = gameObject.AddComponent<Outline>();
        ol.OutlineMode = Outline.Mode.OutlineAll;
        ol.OutlineWidth = 10;
        ol.OutlineColor = teamColor(true);

        mngr.register(this);
        if(weapon != null) weapon.register(mngr);
    }

    // Update is called once per frame
    protected virtual void FixedUpdate()
    {
        if (health <= 0 && lastHealth > 0) die();
        applyDrag(mngr.getTime());
        lastHealth = health;
    }

    protected void applyDrag(MyTime t) {
        bool moved = movedThisFrame;
        movedThisFrame = false; // setup for next frame

        if (rb.linearVelocity.sqrMagnitude > currentMoveSpeed * currentMoveSpeed) rb.linearVelocity *= currentMoveSpeed / rb.linearVelocity.magnitude;
        if (moved|| rb.linearVelocity == Vector3.zero) return;
        Vector3 change = -rb.linearVelocity.normalized * t.delta * drag;
        if (change.sqrMagnitude > rb.linearVelocity.sqrMagnitude) {
            rb.linearVelocity = Vector3.zero;
            return;
        }
        rb.AddForce(-rb.linearVelocity.normalized * t.delta * drag, ForceMode.VelocityChange);
    }

    public virtual void reset() {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = spawnPt;
        rb.rotation = spawnRot;
        transform.position = spawnPt;
        transform.rotation = spawnRot;
        currentMoveSpeed = moveSpeed;
        health = startHealth;
        ol.OutlineColor = teamColor(true);
    }

    public void damage(float dmg) {
        health -= dmg;
    }

    protected virtual void die() {
        ol.OutlineColor = teamColor(false);
        mngr.reportDeath(this);
    }

    protected virtual Color teamColor(bool alive) {
        return alive ? new Color(1,1,0) : new Color(0.5f, 0.5f, 0);
    }

    public void onContinue() {
        ol.OutlineColor = teamColor(health >= 0);
    }

    public virtual string getDesc() {
        return "Hostage";
    }
}
