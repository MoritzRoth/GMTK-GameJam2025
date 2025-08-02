using UnityEngine;
using System.Collections.Generic;

using MyTime = LoopMngr.MyTime;
public class BaseBullet : MonoBehaviour
{
    [HideInInspector]
    public LoopMngr mngr;
    public float dmg = 110;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        upd(mngr.getTime());
    }

    public virtual void upd(MyTime t) {

    }

    public void reset() {
        Destroy(gameObject);
    }

    public void register(LoopMngr mngr) {
        this.mngr = mngr;
        mngr.register(this);
    }
}
