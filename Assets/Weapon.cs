using UnityEngine;

using MyTime = LoopMngr.MyTime;

public class Weapon : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public enum AimType {
        Relative,
        Absolute,
        Targeted
    }

    // properties
    public AimType aimType;
    public GameObject bullet;

    public int magazineSize;
    public int startMags;

    public float reloadTimeout;
    public float shootTimeout;
    public float kickback;

    public bool fullAutomatic;

    // internals
    int ammo;
    int magazines;
    float nextShotReadyAt = -1;
    LoopMngr mngr;

    void Start()
    {
        reset();
    }

    public void shootBegin(Player p, MyTime t) {
        shoot(p, t);
    }

    public void shootCont(Player p, MyTime t) {
        if(fullAutomatic) {
            shoot(p, t);
        }
    }

    void shoot(Player p, MyTime t) {
        if (nextShotReadyAt > t.now) {
            return;
        }

        if (ammo <= 0) {
            nextShotReadyAt = t.now + (magazines > 0 ? reloadTimeout : shootTimeout);
            if (magazines > 0) {
                magazines--;
                ammo = magazineSize;
                // play sound reload
            } else {
                // play sound gun click
            }
            return;
        }

        Vector3 dir = transform.forward;
        if (bullet != null) {
            Vector3 pos = transform.position;
            BaseBullet b = Instantiate(bullet, pos, Quaternion.LookRotation(dir)).GetComponent<BaseBullet>();
            b.register(mngr);
        }
        p.rb.AddForce(-dir * kickback, ForceMode.Impulse);

        // play sound shoot
        ammo--;
        nextShotReadyAt = t.now + (ammo == 0 ? reloadTimeout : shootTimeout);
        if(ammo == 0 && magazines > 0) {
            ammo = magazineSize;
            magazines--;
            // play sound reload
        }
    }

    public void reset() {
        ammo = magazineSize;
        magazines = startMags;
        nextShotReadyAt = -1;
    }

    public void register(LoopMngr mngr) {
        this.mngr = mngr;
        mngr.register(this);
    }
}
