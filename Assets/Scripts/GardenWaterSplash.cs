using UnityEngine;

public class GardenWaterSplash : MonoBehaviour
{
    public LineRenderer ring;
    public SpriteRenderer[] droplets;
    public float skala=1;
    float age;Vector3 origin;
    public void Play(Vector3 position,int order)
    {
        origin=position;transform.position=position;age=0;ring.sortingOrder=order;
        foreach(var drop in droplets)drop.sortingOrder=order+1;RenderSplash(0);gameObject.SetActive(true);
    }
    void Update()
    {
        age+=Time.deltaTime;float k=Mathf.Clamp01(age/.42f);RenderSplash(k);if(k>=1)gameObject.SetActive(false);
    }
    void RenderSplash(float k)
    {
        float radius=Mathf.Lerp(.035f,.23f,1-(1-k)*(1-k))*skala;
        for(int i=0;i<16;i++){float angle=i*Mathf.PI*2/16;Vector3 point=GardenNavigation.World(new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius);ring.SetPosition(i,point);}
        ring.startColor=ring.endColor=new Color(.75f,.9f,.95f,(1-k)*.65f);
        for(int i=0;i<droplets.Length;i++){
            float side=i%2==0?-1:1;droplets[i].transform.localPosition=new Vector3(side*k*.16f,Mathf.Sin(k*Mathf.PI)*.18f,0)*skala;
            droplets[i].transform.localScale=Vector3.one*Mathf.Lerp(.04f,.01f,k)*skala;droplets[i].color=new Color(.77f,.91f,1,1-k);
        }
    }
}
