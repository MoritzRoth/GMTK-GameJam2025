using UnityEngine;
using UnityEngine.UI;

public class PlayPauseBttn : MonoBehaviour
{
    public LoopMngr mngr;
    public Sprite play;
    public Sprite pause;

    Image img;
    bool playing = false;

    void Start() {
        playing = mngr.playing;
        img = GetComponent<Image>();

        setImg(playing);
    }

    // Update is called once per frame
    void Update()
    {
        if(playing != mngr.playing) {
            playing = mngr.playing;
            setImg(playing);
        }
    }

    void setImg(bool p) {
        img.sprite = p ? pause : play;
    }
}
