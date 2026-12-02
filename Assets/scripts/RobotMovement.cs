using UnityEngine;

public class RobotMovement : MonoBehaviour
{
    [Header("Wheel Colliders (physique)")]
    public WheelCollider wheelFL;
    public WheelCollider wheelFR;
    public WheelCollider wheelRL;
    public WheelCollider wheelRR;

    [Header("Wheel Visuals (cylindres)")]
    public Transform wheelFL_Visual;
    public Transform wheelFR_Visual;
    public Transform wheelRL_Visual;
    public Transform wheelRR_Visual;

    [Header("Réglages")]
    public float motorForce = 1f;   // N.m par roue
    public float brakeForce = 5f;
    public float maxSteerAngle = 40f;  // 4 roues directrices
    public float vitesseMax = 0.6f;     // m/s en conduite manuelle
    public float vitesseApproche = 0.2f; // m/s en mode automatique

    [Header("Mode automatique")]
    public bool modeAuto = true;       // touche T pour activer / désactiver
    public Transform target;
    public ArmIK bras;
    public float distanceCote = 0.38f;  // distance cible / robot quand il se gare
    public float avanceVisee = 0.2f;    // distance du point visé sur la ligne

    public enum Etat { Approche, Arret }
    Etat etat = Etat.Approche;
    public Etat EtatActuel { get { return etat; } }
    Vector3 pointGarage;   // point de la ligne à hauteur de la cible
    Vector3 directionLigne;
    bool sousLeRobot;
    Vector3 ciblePlan;     // position de la cible quand la ligne a été tracée
    Vector3 cibleBloquee;  // position de la cible quand on s'est arrêté
    float tempsHorsPortee;
    bool clavierAvant;

    Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Petit véhicule : plus de sous-pas de calcul pour des roues stables
        wheelFL.ConfigureVehicleSubsteps(0.5f, 12, 15);
        if (target != null) Planifier();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            modeAuto = !modeAuto;
            Debug.Log("Mode automatique : " + (modeAuto ? "ON" : "OFF"));
        }
    }

    // Le bras touche bien sur les côtés du robot, mal devant.
    // On trace donc une ligne qui passe à côté de la cible (à distanceCote),
    // et le robot suit cette ligne : il passe le long de la cible
    // et s'arrête quand elle est sur son flanc.
    void Planifier()
    {
        Vector3 u = target.position - transform.position;
        u.y = 0f;
        if (u.magnitude < 0.001f) u = transform.forward;
        u.y = 0f;
        u = u.normalized;
        Vector3 n = new Vector3(-u.z, 0f, u.x);
        Vector3 versRobot = transform.position - target.position;
        if (Vector3.Dot(n, versRobot) < 0f) n = -n; // la ligne passe du côté du robot
        directionLigne = u;
        ciblePlan = target.position;
        pointGarage = target.position + n * distanceCote;
        pointGarage.y = 0f;
        etat = Etat.Approche;
    }

    void FixedUpdate()
    {
        float vertical = Input.GetAxis("Vertical");
        float horizontal = Input.GetAxis("Horizontal");
        bool clavier = Mathf.Abs(vertical) > 0.05f || Mathf.Abs(horizontal) > 0.05f;

        float avance = 0f;   // entre -1 et 1
        float braquage = 0f; // entre -1 et 1
        float limite = vitesseMax;
        bool freinTotal = false;

        if (clavier)
        {
            // Conduite manuelle (flèches ou ZQSD)
            avance = vertical;
            braquage = horizontal;
            if (bras != null) bras.replie = false;
        }
        else if (modeAuto && target != null && bras != null)
        {
            if (clavierAvant) Planifier(); // on reprend après la conduite manuelle

            // La cible a été déplacée (clic) : nouvelle ligne
            if (etat == Etat.Approche && Vector3.Distance(target.position, ciblePlan) > 0.06f)
                Planifier();

            if (etat == Etat.Approche)
            {
                bras.replie = true;
                Vector3 c = transform.InverseTransformPoint(target.position);
                float angleCible = Mathf.Abs(Mathf.Atan2(c.x, c.z) * Mathf.Rad2Deg);
                float distCible = Mathf.Sqrt(c.x * c.x + c.z * c.z);
                limite = vitesseApproche;

                if (bras.Atteignable() && angleCible >= 30f && angleCible <= 150f)
                {
                    // Cible sur le flanc et touchable : on s'arrête
                    etat = Etat.Arret;
                    cibleBloquee = target.position;
                    tempsHorsPortee = 0f;
                }
                else if (sousLeRobot || (Mathf.Abs(c.x) < 0.2f && Mathf.Abs(c.z) < 0.3f))
                {
                    // Cible sous le robot : on recule tout droit pour se dégager
                    sousLeRobot = distCible < 0.5f;
                    avance = c.z >= 0f ? -0.5f : 0.5f;
                    braquage = 0f;
                    if (!sousLeRobot) Planifier();
                }
                else
                {
                    // Position le long de la ligne (0 = à hauteur de la cible)
                    Vector3 pos = transform.position;
                    pos.y = 0f;
                    float s = Vector3.Dot(pos - pointGarage, directionLigne);
                    if (s > 0.3f) // ligne dépassée sans pouvoir toucher : nouvelle ligne
                    {
                        Planifier();
                        s = Vector3.Dot(pos - pointGarage, directionLigne);
                    }

                    // On vise un point sur la ligne, un peu devant nous
                    Vector3 vise = pointGarage + directionLigne * (s + avanceVisee);
                    Vector3 p = transform.InverseTransformPoint(vise);
                    float angle = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;

                    if (Mathf.Abs(angle) > 100f)
                    {
                        // Point visé derrière : marche arrière en braquant
                        avance = -1f;
                        braquage = -Mathf.Sign(angle);
                    }
                    else
                    {
                        avance = 1f;
                        braquage = Mathf.Clamp(angle / maxSteerAngle, -1f, 1f);
                    }
                    if (Mathf.Abs(s) < 0.4f) limite = vitesseApproche * 0.5f; // on ralentit près de la cible
                }
            }

            if (etat == Etat.Arret)
            {
                freinTotal = true;
                bras.replie = false; // le bras se déplie pour toucher

                // La cible a bougé, ou le bras n'y arrive plus : on repart
                if (bras.Atteignable()) tempsHorsPortee = 0f;
                else tempsHorsPortee += Time.fixedDeltaTime;

                if (Vector3.Distance(target.position, cibleBloquee) > 0.06f || tempsHorsPortee > 1.5f)
                    Planifier();
            }
        }
        clavierAvant = clavier;

        // Limite de vitesse : on coupe le moteur au-dessus
        float vitesse = Vector3.Dot(rb.velocity, transform.forward);
        if (Mathf.Abs(vitesse) > limite && Mathf.Sign(vitesse) == Mathf.Sign(avance))
            avance = 0f;

        float motor = freinTotal ? 0f : motorForce * avance;
        float frein = (freinTotal || Mathf.Abs(avance) < 0.01f) ? brakeForce : 0f;

        WheelCollider[] roues = { wheelFL, wheelFR, wheelRL, wheelRR };
        foreach (WheelCollider w in roues)
        {
            w.motorTorque = motor;
            w.brakeTorque = frein;
        }

        // 4 roues directrices : l'arrière braque à l'opposé (virage plus serré)
        float roue = maxSteerAngle * braquage;
        wheelFL.steerAngle = roue;
        wheelFR.steerAngle = roue;
        wheelRL.steerAngle = -roue;
        wheelRR.steerAngle = -roue;

        UpdateWheelVisual(wheelFL, wheelFL_Visual);
        UpdateWheelVisual(wheelFR, wheelFR_Visual);
        UpdateWheelVisual(wheelRL, wheelRL_Visual);
        UpdateWheelVisual(wheelRR, wheelRR_Visual);
    }

    void UpdateWheelVisual(WheelCollider collider, Transform visual)
    {
        Vector3 pos;
        Quaternion rot;
        collider.GetWorldPose(out pos, out rot);
        visual.position = pos;
        // Le cylindre Unity est vertical : on le couche pour qu'il roule
        visual.rotation = rot * Quaternion.Euler(0f, 0f, 90f);
    }
}
