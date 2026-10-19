using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Pointer feedback is local to the button; it does not resize its layout slot.
// A damped spring gives a quick squash on press and a small springy overshoot on release.
public class GardenButtonPress : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
{
    const float PressedScale=.94f,Stiffness=420f,Damping=18f;
    Vector3 restingScale;bool pressed;Button button;float scale=1,velocity;
    void Awake(){restingScale=transform.localScale;button=GetComponent<Button>();}
    public void OnPointerDown(PointerEventData eventData){if(eventData.button==PointerEventData.InputButton.Left&&button&&button.IsInteractable())pressed=true;}
    public void OnPointerUp(PointerEventData eventData){pressed=false;}
    public void OnPointerExit(PointerEventData eventData){pressed=false;}
    void Update()
    {
        if(!button||!button.IsInteractable())pressed=false;
        float target=pressed?PressedScale:1f,dt=Mathf.Min(Time.unscaledDeltaTime,1f/30f);
        velocity+=((target-scale)*Stiffness-velocity*Damping)*dt;scale+=velocity*dt;
        if(!pressed&&Mathf.Abs(scale-1f)<.0005f&&Mathf.Abs(velocity)<.005f){scale=1f;velocity=0f;}
        transform.localScale=restingScale*scale;
    }
    void OnDisable(){pressed=false;scale=1f;velocity=0f;transform.localScale=restingScale;}
}
