using UnityEngine;
using System.Collections.Generic;

public class LoopMngr : MonoBehaviour {
    public class MyTime {
        public MyTime(float now, float dt) { this.now = now; this.delta = dt; }
        public float now;
        public float delta;
    }

    List<Player> players;
    public bool playing = true;
    MyTime time;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        players = new List<Player>();
        time = new MyTime(0, Time.fixedDeltaTime);
    }

    // Update is called once per frame
    void FixedUpdate() {
        if (playing) {
            time.now += time.delta;
        }

        if (Input.GetKeyDown(KeyCode.KeypadEnter)) {
            time.now = 0;
            foreach (Player p in players) {
                p.reset();
            }
        }
    }

    public MyTime getTime() {
        return time;
    }

    public void register(Player p) {
        players.Add(p);
    }
}
