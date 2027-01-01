using UnityEngine;
// WheelStyleAnimator drives the parent. Retract the barrel behind the face
// before its shrinking radius reaches the caliper.
public sealed class ScorpioBarrel : MonoBehaviour
{
    public const float Lip=.117f;
    public const float MinDepth=.13f;
    public const float Transition=.04f;
    public float sign;
    public static float Depth(float s)=>Mathf.Max(MinDepth,1f-(1f-s)/Transition);
    void OnEnable()=>Align();
    void LateUpdate()=>Align();
    void Align(){
        float s=transform.parent.localScale.x;
        float depth=Depth(s);
        transform.localScale=new Vector3(depth,1,1);
        transform.localPosition=Vector3.right*(-sign*Lip*depth);
    }
}
