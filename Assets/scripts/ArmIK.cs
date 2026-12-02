using UnityEngine;

// Modèle géométrique inverse du bras :
// on donne une position (la cible), le script calcule les angles
// des articulations pour que le bout de la main touche la cible.
public class ArmIK : MonoBehaviour
{
    [Header("Articulations (glisser depuis la Hierarchy)")]
    public ArticulationBody armBase;   // ArmBase
    public ArticulationBody shoulder;  // rotation autour de l'axe vertical
    public ArticulationBody upperArm;  // épaule (tangage)
    public ArticulationBody forearm;   // coude
    public ArticulationBody hand;      // poignet

    [Header("Cible à toucher")]
    public Transform target;

    [Header("Géométrie du bras (mesurée dans la scène)")]
    public float h0 = 0.04f;  // hauteur de l'épaule au-dessus de ArmBase
    public float L1 = 0.3f;   // longueur bras (allongé)
    public float L2 = 0.26f;  // longueur avant-bras (allongé)
    public float L3 = 0.1f;   // longueur main

    // Angles de la pose de départ (déjà inclus dans les anchors)
    const float rest1 = -20f, rest2 = 45f, rest3 = -25f;

    [Header("Zone interdite : châssis + roues (repère ArmBase)")]
    public Vector3 boiteMin = new Vector3(-0.26f, -0.32f, -0.35f);
    public Vector3 boiteMax = new Vector3(0.26f, -0.04f, 0.35f);

    [Header("Réglages")]
    public float handAngle = 180f; // orientation voulue de la main (180 = vers le bas)
    public bool autoCalibrer = true; // trouve tout seul le sens de rotation des moteurs
    public float sens = 1f;          // sens des articulations de tangage
    public float sensBase = 1f;      // sens de la rotation de la base

    bool atteignable;

    [Header("Vitesse du bras")]
    public float vitesseBras = 45f; // degrés par seconde
    float cYaw, c1, c2, c3;          // angles actuellement commandés

    [HideInInspector] public bool replie = false; // piloté par RobotMovement

    // Calibration : au démarrage, on bouge un peu le bras
    // et on regarde de quel côté part la main.
    bool calibration;
    float debutCalib;
    Vector3 mainDepart;

    void Start()
    {
        if (!autoCalibrer) return;
        calibration = true;
        debutCalib = Time.time;
        mainDepart = armBase.transform.InverseTransformPoint(BoutDeLaMain());
        SetTarget(shoulder, 20f, 1f);
        SetTarget(upperArm, 10f, 1f);
    }

    void FixedUpdate()
    {
        if (calibration)
        {
            if (Time.time - debutCalib < 1f) return;
            Vector3 m = armBase.transform.InverseTransformPoint(BoutDeLaMain());
            // Avec nos conventions, +10° à l'épaule avance la main (z),
            // +20° à la base la décale vers x.
            sens = (m.z - mainDepart.z) >= 0f ? 1f : -1f;
            sensBase = (m.x - mainDepart.x) >= 0f ? 1f : -1f;
            calibration = false;
            Debug.Log("Calibration : sens = " + sens + ", sensBase = " + sensBase);
        }

        if (target == null) return;

        // 1. Cible dans le repère de ArmBase
        Vector3 p = armBase.transform.InverseTransformPoint(target.position);

        // 2. Rotation de la base : on se tourne vers la cible
        float yaw = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;
        float r = Mathf.Sqrt(p.x * p.x + p.z * p.z); // distance horizontale
        float h = p.y;                                // hauteur

        // 3. Problème plan à 3 segments
        float q1, q2, q3;
        atteignable = Resoudre(r, h, yaw, out q1, out q2, out q3);
        if (!atteignable || replie)
        {
            // Bras replié (robot en route) ou cible hors de portée :
            // position de repos
            yaw = 0f; q1 = 0f; q2 = 0f; q3 = 0f;
        }

        // 4. On avance doucement vers les angles voulus (vitesse limitée)
        float pas = vitesseBras * Time.fixedDeltaTime;
        cYaw = Mathf.MoveTowards(cYaw, yaw, pas);
        c1 = Mathf.MoveTowards(c1, q1, pas);
        c2 = Mathf.MoveTowards(c2, q2, pas);
        c3 = Mathf.MoveTowards(c3, q3, pas);

        SetTarget(shoulder, cYaw, sensBase);
        SetTarget(upperArm, c1, sens);
        SetTarget(forearm, c2, sens);
        SetTarget(hand, c3, sens);
    }

    public bool Atteignable() { return atteignable; }

    // Pour l'affichage : angles commandés et angles réels (degrés)
    public float[] AnglesCommandes() { return new float[] { cYaw, c1, c2, c3 }; }
    public float[] AnglesReels()
    {
        return new float[] {
            sensBase * shoulder.jointPosition[0] * Mathf.Rad2Deg,
            sens * upperArm.jointPosition[0] * Mathf.Rad2Deg,
            sens * forearm.jointPosition[0] * Mathf.Rad2Deg,
            sens * hand.jointPosition[0] * Mathf.Rad2Deg };
    }
    public float Erreur()
    {
        return target == null ? 0f : Vector3.Distance(BoutDeLaMain(), target.position);
    }

    // Cherche des angles valides. On essaie d'abord la main vers le bas,
    // puis des orientations de plus en plus éloignées.
    bool Resoudre(float r, float h, float yaw, out float q1, out float q2, out float q3)
    {
        q1 = q2 = q3 = 0f;
        for (int i = 0; i <= 72; i++)
        {
            float delta = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 5f;
            float a = handAngle + delta; // angle absolu de la main

            // Position du poignet = cible moins la main
            float wr = r - L3 * Mathf.Sin(a * Mathf.Deg2Rad);
            float wh = h - L3 * Mathf.Cos(a * Mathf.Deg2Rad) - h0;

            // Loi des cosinus pour le coude
            float c = (wr * wr + wh * wh - L1 * L1 - L2 * L2) / (2f * L1 * L2);
            if (Mathf.Abs(c) > 1f) continue; // trop loin ou trop près

            for (int s = 1; s >= -1; s -= 2) // deux solutions : coude haut / bas
            {
                float coude = s * Mathf.Acos(c) * Mathf.Rad2Deg;
                float phi1 = Mathf.Atan2(wr, wh) * Mathf.Rad2Deg
                           - Mathf.Atan2(L2 * Mathf.Sin(coude * Mathf.Deg2Rad),
                                         L1 + L2 * Mathf.Cos(coude * Mathf.Deg2Rad)) * Mathf.Rad2Deg;

                float t1 = phi1 - rest1;
                float t2 = coude - rest2;
                float t3 = Mathf.DeltaAngle(0f, a - phi1 - coude - rest3);

                if (DansLimites(upperArm, t1) && DansLimites(forearm, t2) && DansLimites(hand, t3)
                    && !TraverseLeRobot(yaw, phi1, phi1 + coude, a))
                {
                    q1 = t1; q2 = t2; q3 = t3;
                    return true;
                }
            }
        }
        return false;
    }

    // Vérifie si un segment du bras passe dans le châssis ou les roues.
    // On teste 10 points sur chaque segment.
    bool TraverseLeRobot(float yaw, float a1, float a2, float a3)
    {
        float sy = Mathf.Sin(yaw * Mathf.Deg2Rad), cy = Mathf.Cos(yaw * Mathf.Deg2Rad);
        float[] longueurs = { L1, L2, L3 };
        float[] angles = { a1, a2, a3 };
        float r = 0f, h = h0;
        for (int s = 0; s < 3; s++)
        {
            float dr = longueurs[s] * Mathf.Sin(angles[s] * Mathf.Deg2Rad);
            float dh = longueurs[s] * Mathf.Cos(angles[s] * Mathf.Deg2Rad);
            for (int k = 1; k <= 10; k++)
            {
                float rr = r + dr * k / 10f, hh = h + dh * k / 10f;
                float x = rr * sy, z = rr * cy;
                if (x > boiteMin.x && x < boiteMax.x && hh > boiteMin.y && hh < boiteMax.y
                    && z > boiteMin.z && z < boiteMax.z)
                    return true;
            }
            r += dr; h += dh;
        }
        return false;
    }

    bool DansLimites(ArticulationBody b, float angle)
    {
        float v = sens * angle;
        return v >= b.xDrive.lowerLimit && v <= b.xDrive.upperLimit;
    }

    void SetTarget(ArticulationBody b, float angle, float s)
    {
        ArticulationDrive d = b.xDrive;
        d.target = s * angle;
        b.xDrive = d;
    }

    // Bout de la main (pour vérifier)
    public Vector3 BoutDeLaMain()
    {
        return hand.transform.TransformPoint(0f, L3, 0f);
    }

    void Update()
    {
        if (target == null) return;
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (!atteignable)
                Debug.Log("Cible hors de portée du bras");
            else
                Debug.Log("Erreur main-cible : " +
                          Vector3.Distance(BoutDeLaMain(), target.position).ToString("F3") + " m");
        }
    }

    void OnDrawGizmos()
    {
        if (target == null || hand == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(target.position, 0.016f);
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(BoutDeLaMain(), 0.01f);
    }
}
