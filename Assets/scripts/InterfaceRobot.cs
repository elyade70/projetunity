using UnityEngine;

// À placer sur la caméra.
// - Clic gauche sur le sol : déplace la cible
// - Affiche l'état du robot et du bras en haut à gauche
public class InterfaceRobot : MonoBehaviour
{
    public RobotMovement robot;
    public ArmIK bras;
    public Transform target;
    public Collider sol;

    Camera cam;
    GUIStyle style;
    readonly string[] noms = { "Base", "Epaule", "Coude", "Poignet" };

    void Start()
    {
        cam = GetComponent<Camera>();
    }

    void Update()
    {
        // Clic gauche : on place la cible là où la souris touche le sol
        if (Input.GetMouseButtonDown(0) && target != null && sol != null)
        {
            Ray rayon = cam.ScreenPointToRay(Input.mousePosition);
            RaycastHit impact;
            if (sol.Raycast(rayon, out impact, 100f))
                target.position = impact.point;
        }
    }

    void OnGUI()
    {
        if (robot == null || bras == null || target == null) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = 15;
            style.normal.textColor = Color.white;
        }

        Vector3 d = target.position - robot.transform.position;
        d.y = 0f;

        string etat = !robot.modeAuto ? "Manuel"
                    : robot.EtatActuel == RobotMovement.Etat.Approche ? "Approche" : "Arret - le bras touche";

        string texte =
            "Mode auto : " + (robot.modeAuto ? "ON" : "OFF") + "\n" +
            "Etat : " + etat + "\n" +
            "Distance robot-cible : " + (d.magnitude * 100f).ToString("F1") + " cm\n" +
            "Erreur main-cible : " + (bras.Erreur() * 1000f).ToString("F1") + " mm\n" +
            "Cible atteignable : " + (bras.Atteignable() ? "oui" : "non") + "\n\n" +
            "Articulation   commande   reel\n";

        float[] c = bras.AnglesCommandes();
        float[] r = bras.AnglesReels();
        for (int i = 0; i < 4; i++)
            texte += noms[i].PadRight(12) + c[i].ToString("F1").PadLeft(8) + "°" +
                     r[i].ToString("F1").PadLeft(9) + "°\n";

        texte += "\nClic gauche : placer la cible\nT : mode auto   ZQSD / fleches : conduite";

        GUI.Box(new Rect(10, 10, 330, 300), "");
        GUI.Label(new Rect(20, 15, 320, 300), texte, style);
    }
}
