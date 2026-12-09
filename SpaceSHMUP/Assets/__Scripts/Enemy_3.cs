using UnityEngine;

// Enemy_3 swoops down on a three-point Bezier curve (start above the screen, a control point far below it, an end
// point above the screen again) and flips over as it turns.
public class Enemy_3 : Enemy {
    [Header("Enemy_3 Inscribed Fields")]
    public float   lifeTime = 5;
    public Vector2 midpointYRange = new Vector2(1.5f, 3);
    [Tooltip("Draw the Bezier points and path in the Scene pane")]
    public bool    drawDebugInfo = true;

    [Header("Enemy_3 Private Fields")]
    [SerializeField] private Vector3[] points;
    [SerializeField] private float     birthTime;

    void Start() {
        points = new Vector3[3];
        points[0] = pos;   // Main.SpawnEnemy() has already placed the ship above the screen

        float xMin = -bndCheck.camWidth + bndCheck.radius;
        float xMax =  bndCheck.camWidth - bndCheck.radius;

        // control point well below the bottom of the screen
        points[1] = Vector3.zero;
        points[1].x = Random.Range(xMin, xMax);
        float midYMult = Random.Range(midpointYRange[0], midpointYRange[1]);
        points[1].y = -bndCheck.camHeight * midYMult;

        // end point back above the top
        points[2] = Vector3.zero;
        points[2].y = pos.y;
        points[2].x = Random.Range(xMin, xMax);

        birthTime = Time.time;

        if (drawDebugInfo) DrawDebug();
    }

    public override void Move() {
        float u = (Time.time - birthTime) / lifeTime;
        if (u > 1) {
            Destroy(this.gameObject);
            return;
        }

        transform.rotation = Quaternion.Euler(u * 180, 0, 0);

        // ease the curve so the ship does not crawl through the bottom of the turn
        u = u - 0.1f * Mathf.Sin(u * Mathf.PI * 2);
        pos = Utils.Bezier(u, points);
        // no base.Move()
    }

    // Visual debugging: the control lines in cyan/yellow and the curve fading from cyan to yellow, shown for the
    // ship's whole life.
    void DrawDebug() {
        Debug.DrawLine(points[0], points[1], Color.cyan, lifeTime);
        Debug.DrawLine(points[1], points[2], Color.yellow, lifeTime);

        float numSections = 20;
        Vector3 prevPoint = points[0];
        for (int i = 1; i < numSections; i++) {
            float u = i / numSections;
            Vector3 pt = Utils.Bezier(u, points);
            Color col = Color.Lerp(Color.cyan, Color.yellow, u);
            Debug.DrawLine(prevPoint, pt, col, lifeTime);
            prevPoint = pt;
        }
    }
}
