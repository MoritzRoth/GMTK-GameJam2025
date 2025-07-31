using UnityEngine;
using System.Collections.Generic;

public class LoopMngr : MonoBehaviour {
    public class MyTime {
        public MyTime(float now, float dt) { this.now = now; this.delta = dt; }
        public float now;
        public float delta;
    }

    List<Player> players;
    List<Weapon> weapons;
    List<BaseBullet> bullets;
    public bool playing = true;
    MyTime time;

    bool resetNextFixedUpdate = false;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake() {
        players = new List<Player>();
        weapons = new List<Weapon>();
        bullets = new List<BaseBullet>();
        time = new MyTime(0, Time.fixedDeltaTime);
    }

    private void Update() {
        if (Input.GetKeyDown(KeyCode.KeypadEnter)) {
            resetNextFixedUpdate = true;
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
    }

    void reset() {
        time.now = 0;
        foreach (Player p in players) {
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
    }

    public MyTime getTime() {
        return time;
    }

    public void register(Player p) {
        players.Add(p);
    }
    public void register(Weapon w) {
        weapons.Add(w);
    }

    public void register(BaseBullet b) {
        bullets.Add(b);
    }
}
