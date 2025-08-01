using UnityEngine;
using System.Collections.Generic;

using MyTime = LoopMngr.MyTime;

public class Weapon : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public enum AimType {
        Relative,
        Absolute,
        Targeted
    }

    enum GunSound {
        Shoot,
        Reload,
        Click
    }

    // properties
    public AimType aimType;
    public GameObject bullet;

    public AudioClip shootSound;
    [Range(0f,1f)]
    public float shootVolume = 0.5f;
    public AudioClip reloadSound;
    [Range(0f,1f)]
    public float reloadVolume = 0.5f;
    public AudioClip emptyClickSound;
    [Range(0f,1f)]
    public float emptyClickVolume = 0.5f;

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
    AudioSource src;
    Dictionary<GunSound, (AudioClip, float)> sounds;
    

    void Start()
    {
        reset();
        src = GetComponent<AudioSource>();
        sounds = new Dictionary<GunSound, (AudioClip, float)>();

        sounds.Add(GunSound.Shoot, (shootSound, shootVolume));
        sounds.Add(GunSound.Reload, (reloadSound, reloadVolume));
        sounds.Add(GunSound.Click, (emptyClickSound, emptyClickVolume));
    }

    public void shootBegin(CmdEntity p, MyTime t) {
        shoot(p, t);
    }

    public void shootCont(CmdEntity p, MyTime t) {
        if(fullAutomatic) {
            shoot(p, t);
        }
    }

    void shoot(CmdEntity p, MyTime t) {
        if (nextShotReadyAt > t.now) {
            return;
        }

        if (ammo <= 0) {
            nextShotReadyAt = t.now + (magazines > 0 ? reloadTimeout : shootTimeout);
            if (magazines > 0) {
                magazines--;
                ammo = magazineSize;
                play(GunSound.Reload);
            } else {
                play(GunSound.Click);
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

        play(GunSound.Shoot);
        ammo--;
        nextShotReadyAt = t.now + (ammo == 0 ? reloadTimeout : shootTimeout);
        if(ammo == 0 && magazines > 0) {
            ammo = magazineSize;
            magazines--;
            play(GunSound.Reload);
        }
    }

    public void reset() {
        ammo = magazineSize;
        magazines = startMags;
        nextShotReadyAt = shootTimeout; // avoid instant shoot on spawn
    }

    public void register(LoopMngr mngr) {
        this.mngr = mngr;
        mngr.register(this);
    }

    void play(GunSound s) {
        (var clip, float vol) = sounds[s];
        if (clip == null) return;
        src.clip = clip;
        src.volume = vol;
        src.Play();
    }
}
