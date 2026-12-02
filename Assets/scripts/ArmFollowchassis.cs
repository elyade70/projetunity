using UnityEngine;

public class ArmFollowChassis : MonoBehaviour
{
    public ArticulationBody armBase;   // glisse "ArmBase" ici
    public Transform chassis;          // glisse "chassis" ici

    private Vector3 localOffset;       // position du bras par rapport au châssis
    private Quaternion localRotOffset;

    void Start()
    {
        // Calcule le décalage initial entre chassis et armBase, une seule fois
        localOffset = chassis.InverseTransformPoint(armBase.transform.position);
        localRotOffset = Quaternion.Inverse(chassis.rotation) * armBase.transform.rotation;

        // Le bras ne doit pas pousser le châssis
        Collider chassisCol = chassis.GetComponent<Collider>();
        foreach (Collider c in armBase.GetComponentsInChildren<Collider>())
            Physics.IgnoreCollision(c, chassisCol);
    }

    void FixedUpdate()
    {
        Vector3 targetPos = chassis.TransformPoint(localOffset);
        Quaternion targetRot = chassis.rotation * localRotOffset;
        armBase.TeleportRoot(targetPos, targetRot);
    }
}
