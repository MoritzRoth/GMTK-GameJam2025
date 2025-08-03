using UnityEngine;
using UnityEngine.AI;

using MyTime = LoopMngr.MyTime;
public class Enemy : CmdEntity
{
    enum State {
        Guard,
        Seek,
        Attack,
        Dead
    }

    public float reactionTime = 0.5f;

    Player target;
    Vector3 lastKnownTargetPos;
    State state;
    float gunPullTimeout = -1;
    float shootTimeout = -1;

    NavMeshAgent agent;
    

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    protected override void Start()
    {
        base.Start();
        weapon.emptyClickSound = null;  // we always try to shoot if possible, this would spam that sound
        agent = GetComponent<NavMeshAgent>();
        agent.updatePosition = false;
        agent.updateRotation = false;
    }

    // Update is called once per frame
    protected override void FixedUpdate()
    {
        MyTime t = mngr.getTime();
        switch(state) {
            case State.Guard:
                guard(t);
                break;
            case State.Seek:
                seek(t);
                break;
            case State.Attack:
                attack(t);
                break;
            case State.Dead:
                break;
        }

        base.FixedUpdate();
    }

    void guard(MyTime t) {
        float bestDist = float.MaxValue;
        Player closest = null;
        foreach (CmdEntity e in mngr.players) {
            Player p = e as Player;
            if (p == null) continue;
            RaycastHit hitInfo;
            bool hit = Physics.Raycast(new Ray(rb.position, p.rb.position - rb.position), out hitInfo);
            if (!hit || p.state == Player.State.Dead || !hitInfo.collider.transform.IsChildOf(p.transform) || hitInfo.distance >= bestDist) continue;
            closest = p;
            bestDist = hitInfo.distance;
        }

        if (closest != null) {
            target = closest;
            lastKnownTargetPos = target.transform.position;
            state = State.Attack;
            gunPullTimeout = t.now + reactionTime;
            shootTimeout = gunPullTimeout + reactionTime;
        }
    }

    void seek(MyTime t) {
        if(agent.pathPending) {
            guard(t);
            return;
        }

        if(agent.remainingDistance <= agent.stoppingDistance) {
            state = State.Guard;
            return;
        }

        MoveCmd m = new MoveCmd(t.now, agent.desiredVelocity.normalized);
        AimCmd a = new AimCmd(t.now, agent.steeringTarget, agent.desiredVelocity.normalized, null);
        a.begin(this, t);
        m.begin(this, t);
        agent.Warp(transform.position);
        agent.SetDestination(lastKnownTargetPos);

        guard(t);
    }

    void attack(MyTime t) {
        RaycastHit hitInfo;
        Vector3 pos = target.transform.position;
        Vector3 dir = pos - rb.position;
        bool hit = Physics.Raycast(new Ray(rb.position, dir), out hitInfo);
        if (!hit || !hitInfo.collider.transform.IsChildOf(target.transform)) {
            state = State.Seek;
            agent.SetDestination(lastKnownTargetPos);
            return;
        }
        lastKnownTargetPos = pos;

        
        if (gunPullTimeout <= t.now) new AimCmd(t.now, pos, dir, target.gameObject).begin(this, t);
        if (shootTimeout <= t.now) new ShootCmd(t.now).begin(this, t);

        if (target.state == Player.State.Dead) {
            state = State.Guard;
        }
    }

    public override void reset() {
        base.reset();
        state = State.Guard;
        gunPullTimeout = -1;
        shootTimeout = -1;
        agent.ResetPath();
        lastKnownTargetPos = transform.position;
        target = null;
    }

    protected override void die() {
        base.die();
        state = State.Dead;
    }

    protected override Color teamColor(bool alive) {
        return alive ? new Color(1,0,0) : new Color(0.5f, 0,0);
    }

    public override string getDesc() {
        string prefix = "";
        switch(state) {
            case State.Guard:
                prefix = "Guarding";
                break;
            case State.Seek:
                prefix = "Seeking";
                break;
            case State.Attack:
                prefix = "Attacking";
                break;
            case State.Dead:
                prefix = "Dead";
                break;
        }
        return (prefix == "" ? "" : (prefix + " ")) + "Enemy";
    }
}
