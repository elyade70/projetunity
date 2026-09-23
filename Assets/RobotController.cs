using UnityEngine;

public class RobotController : MonoBehaviour
{
    public float vitesse = 5f;
    public float rotation = 100f;

    public Transform epaule;
    public Transform coude;
    public Transform poignet;

    public float vitesseBras = 50f;

    [Header("Épaule")]
    public float epauleMin = -90f;
    public float epauleMax = 90f;
    [Tooltip("Angle de base (pose de repos) à conserver. Mets -90 si le test montre que c'était voulu, sinon laisse 0.")]
    public float epauleAngleDepart = 0f;

    [Header("Coude")]
    public float coudeMin = 0f;
    public float coudeMax = 120f;
    public float coudeAngleDepart = 0f;

    [Header("Poignet")]
    public float poignetMin = -90f;
    public float poignetMax = 90f;
    public float poignetAngleDepart = 0f;

    // Angles relatifs pilotés par le clavier, indépendants de l'angle de départ
    private float angleEpaule = 0f;
    private float angleCoude = 0f;
    private float anglePoignet = 0f;

    void Update()
    {
        // Déplacement du robot
        float mouvement = Input.GetAxis("Vertical");
        float direction = Input.GetAxis("Horizontal");

        transform.Translate(
            Vector3.forward * mouvement * vitesse * Time.deltaTime
        );

        transform.Rotate(
            Vector3.up * direction * rotation * Time.deltaTime
        );

        // Épaule : R / F
        if (Input.GetKey(KeyCode.R))
            angleEpaule += vitesseBras * Time.deltaTime;

        if (Input.GetKey(KeyCode.F))
            angleEpaule -= vitesseBras * Time.deltaTime;

        angleEpaule = Mathf.Clamp(angleEpaule, epauleMin, epauleMax);

        epaule.localRotation = Quaternion.Euler(
            epauleAngleDepart + angleEpaule,
            0f,
            0f
        );

        // Coude : T / G
        if (Input.GetKey(KeyCode.T))
            angleCoude += vitesseBras * Time.deltaTime;

        if (Input.GetKey(KeyCode.G))
            angleCoude -= vitesseBras * Time.deltaTime;

        angleCoude = Mathf.Clamp(angleCoude, coudeMin, coudeMax);

        coude.localRotation = Quaternion.Euler(
            coudeAngleDepart + angleCoude,
            0f,
            0f
        );

        // Poignet : Y / H
        if (Input.GetKey(KeyCode.Y))
            anglePoignet += vitesseBras * Time.deltaTime;

        if (Input.GetKey(KeyCode.H))
            anglePoignet -= vitesseBras * Time.deltaTime;

        anglePoignet = Mathf.Clamp(anglePoignet, poignetMin, poignetMax);

        poignet.localRotation = Quaternion.Euler(
            poignetAngleDepart + anglePoignet,
            0f,
            0f
        );
    }
}