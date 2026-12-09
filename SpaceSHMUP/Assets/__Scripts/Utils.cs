using UnityEngine;

// Static helpers used across the project.
public class Utils : MonoBehaviour {

    //== Bezier curves =========================================================

    /// <summary>
    /// Bezier interpolation for any number of points: each row of the table lerps the row below it by u until a
    /// single point is left.
    /// </summary>
    /// <param name="u">Amount of interpolation, 0..1</param>
    /// <param name="points">The control points (an array or a list of Vector3 arguments)</param>
    static public Vector3 Bezier(float u, params Vector3[] points) {
        int n = points.Length;
        Vector3[,] vArr = new Vector3[n, n];
        int r = n - 1;
        for (int c = 0; c < n; c++) {
            vArr[r, c] = points[c];
        }
        for (r--; r >= 0; r--) {
            for (int c = 0; c <= r; c++) {
                vArr[r, c] = Vector3.LerpUnclamped(vArr[r + 1, c], vArr[r + 1, c + 1], u);
            }
        }
        return vArr[0, 0];
    }

    //== Materials ===============================================================

    /// <summary>Returns the material of every Renderer on go and its children.</summary>
    static public Material[] GetAllMaterials(GameObject go) {
        Renderer[] rends = go.GetComponentsInChildren<Renderer>();
        Material[] mats = new Material[rends.Length];
        for (int i = 0; i < rends.Length; i++) {
            mats[i] = rends[i].material;
        }
        return mats;
    }
}
