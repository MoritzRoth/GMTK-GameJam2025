using UnityEngine;

public class KineticBullet : BaseBullet
{
    public float speed;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GetComponent<Rigidbody>().AddForce(transform.forward * speed, ForceMode.VelocityChange);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    private void OnCollisionEnter(Collision collision) {
        GameObject go = collision.gameObject;
        CmdEntity entity = go.GetComponent<CmdEntity>();
        if (entity == null) entity = go.GetComponentInChildren<CmdEntity>();
        if (entity == null) entity = go.GetComponentInParent<CmdEntity>();
        if (entity != null) entity.damage(dmg);
        reset();
    }
}
