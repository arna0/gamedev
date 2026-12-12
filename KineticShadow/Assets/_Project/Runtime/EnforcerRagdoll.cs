using UnityEngine;

namespace KineticShadow.Escape
{
    // A motor-driven skeleton follows the visual IK targets. Only the puppet
    // collides after release, so animated arms cannot trap the running player.
    public sealed class EnforcerRagdoll : MonoBehaviour
    {
        Rigidbody2D root;
        FluidKineticAnimator rig;
        readonly HingeJoint2D[] hinges=new HingeJoint2D[8];
        readonly Rigidbody2D[] bones=new Rigidbody2D[8];
        bool released;
        public void Bind(Rigidbody2D parent,FluidKineticAnimator animator)
        {
            root=parent; rig=animator;
            for(int i=0;i<bones.Length;i++)
            {
                var target=rig.bones[i];
                var go=Art.Node(transform,"Motor "+i).gameObject;
                go.layer=Layers.Debris;
                go.transform.SetPositionAndRotation(target.position,target.rotation);
                var rb=bones[i]=go.AddComponent<Rigidbody2D>();
                rb.mass=.045f;
                rb.gravityScale=0;
                var col=go.AddComponent<CapsuleCollider2D>();
                col.size=new Vector2(.14f,rig.lengths[i]);
                col.offset=Vector2.down*(rig.lengths[i]*.45f);
                col.enabled=false;
                var h=hinges[i]=go.AddComponent<HingeJoint2D>();
                h.connectedBody=i%2==1 ? bones[i-1] : root;
                h.autoConfigureConnectedAnchor=false;
                h.connectedAnchor=h.connectedBody.transform.InverseTransformPoint(target.position);
                h.useMotor=true;
            }
        }
        void FixedUpdate()
        {
            if(released) return;
            for(int i=0;i<hinges.Length;i++)
            {
                float error=Mathf.DeltaAngle(bones[i].rotation,rig.bones[i].eulerAngles.z);
                hinges[i].motor=new JointMotor2D{motorSpeed=Mathf.Clamp(error*16,-640,640),maxMotorTorque=.6f};
            }
        }
        public void Release(Vector2 impulse)
        {
            released=true;
            rig.StopPose();
            root.bodyType=RigidbodyType2D.Dynamic;
            root.freezeRotation=false;
            gameObject.layer=Layers.Debris;
            var torso=gameObject.AddComponent<BoxCollider2D>();
            torso.size=new Vector2(.36f,.53f);
            torso.offset=Vector2.up*.25f;
            root.AddForce(impulse,ForceMode2D.Impulse);
            root.angularVelocity=impulse.x>0 ? -230:230;
            for(int i=bones.Length-1;i>=0;i--)
            {
                var b=bones[i];
                hinges[i].useMotor=false;
                b.gravityScale=2;
                b.GetComponent<Collider2D>().enabled=true;
                rig.bones[i].SetParent(b.transform,false);
                rig.bones[i].localPosition=Vector3.zero;
                rig.bones[i].localRotation=Quaternion.identity;
            }
        }
    }
}
