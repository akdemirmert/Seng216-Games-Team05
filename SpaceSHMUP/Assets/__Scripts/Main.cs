using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs the game from _MainCamera: spawns random enemies above the screen, holds the weapon definitions, drops
// PowerUps where ships are destroyed and reloads the scene a little while after the Hero dies.
public class Main : MonoBehaviour {
    static private Main S;
    static private Dictionary<eWeaponType, WeaponDefinition> WEAP_DICT;

    [Header("Inscribed")]
    public bool                spawnEnemies = true;
    public GameObject[]        prefabEnemies;               // repeat a prefab to make it more common
    public float               enemySpawnPerSecond = 0.5f;
    public float               enemyInsetDefault = 1.5f;    // keeps spawns away from the side edges
    public float               gameRestartDelay = 2;
    public GameObject          prefabPowerUp;
    public WeaponDefinition[]  weaponDefinitions;
    public eWeaponType[]       powerUpFrequency = new eWeaponType[] {
                                   eWeaponType.blaster, eWeaponType.blaster,
                                   eWeaponType.spread,  eWeaponType.shield };

    private BoundsCheck bndCheck;

    void Awake() {
        S = this;
        bndCheck = GetComponent<BoundsCheck>();

        Invoke(nameof(SpawnEnemy), 1f / enemySpawnPerSecond);

        // look-up table from weapon type to its definition
        WEAP_DICT = new Dictionary<eWeaponType, WeaponDefinition>();
        foreach (WeaponDefinition def in weaponDefinitions) {
            WEAP_DICT[def.type] = def;
        }
    }

    public void SpawnEnemy() {
        if (!spawnEnemies) {
            Invoke(nameof(SpawnEnemy), 1f / enemySpawnPerSecond);
            return;
        }

        int ndx = Random.Range(0, prefabEnemies.Length);
        GameObject go = Instantiate<GameObject>(prefabEnemies[ndx]);

        // use the ship's own BoundsCheck radius so it starts fully off screen and never half off the side
        float enemyInset = enemyInsetDefault;
        if (go.GetComponent<BoundsCheck>() != null) {
            enemyInset = Mathf.Abs(go.GetComponent<BoundsCheck>().radius);
        }

        Vector3 pos = Vector3.zero;
        float xMin = -bndCheck.camWidth + enemyInset;
        float xMax =  bndCheck.camWidth - enemyInset;
        pos.x = Random.Range(xMin, xMax);
        pos.y = bndCheck.camHeight + enemyInset;
        go.transform.position = pos;

        // Invoke (not InvokeRepeating) so a changed enemySpawnPerSecond takes effect at once
        Invoke(nameof(SpawnEnemy), 1f / enemySpawnPerSecond);
    }

    void DelayedRestart() {
        Invoke(nameof(Restart), gameRestartDelay);
    }

    void Restart() {
        SceneManager.LoadScene("__Scene_0");
    }

    static public void HERO_DIED() {
        S.DelayedRestart();
    }

    /// <summary>Returns the WeaponDefinition for wt, or a new one of type none if there is none.</summary>
    static public WeaponDefinition GET_WEAPON_DEFINITION(eWeaponType wt) {
        if (WEAP_DICT.ContainsKey(wt)) {
            return WEAP_DICT[wt];
        }
        return new WeaponDefinition();
    }

    /// <summary>Called once by every Enemy that is shot down; sometimes leaves a PowerUp in its place.</summary>
    static public void SHIP_DESTROYED(Enemy e) {
        HUD.ADD_SCORE(e.score);   // HUD polish: the score counter (not part of the chapter)

        if (Random.value <= e.powerUpDropChance) {
            int ndx = Random.Range(0, S.powerUpFrequency.Length);
            eWeaponType pUpType = S.powerUpFrequency[ndx];

            GameObject go = Instantiate<GameObject>(S.prefabPowerUp);
            PowerUp pUp = go.GetComponent<PowerUp>();
            pUp.SetType(pUpType);
            pUp.transform.position = e.transform.position;
        }
    }
}
