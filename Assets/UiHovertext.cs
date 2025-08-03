using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


public class UiHovertext : MonoBehaviour
{

    Button btn;
    Image img;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        img = GetComponent<Image>();
        btn = transform.parent.GetComponent<Button>();
        EventTrigger events = transform.parent.gameObject.AddComponent<EventTrigger>();

        // Pointer Enter
        EventTrigger.Entry enterEntry = new EventTrigger.Entry();
        enterEntry.eventID = EventTriggerType.PointerEnter;
        enterEntry.callback.AddListener((eventData) => { onHover(); });
        events.triggers.Add(enterEntry);

        // Pointer Exit
        EventTrigger.Entry exitEntry = new EventTrigger.Entry();
        exitEntry.eventID = EventTriggerType.PointerExit;
        exitEntry.callback.AddListener((eventData) => { onLeave(); });
        events.triggers.Add(exitEntry);

        onLeave();
    }

    void onHover() {
        img.enabled = true;
        for(int i = 0; i < transform.childCount; i++) {
            transform.GetChild(i).gameObject.SetActive(true);
        }
    }

    void onLeave() {
        img.enabled = false;
        for (int i = 0; i < transform.childCount; i++) {
            transform.GetChild(i).gameObject.SetActive(false);
        }
    }
}
