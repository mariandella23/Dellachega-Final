using UnityEngine;
using System.Collections.Generic;

namespace CatacumbasWhitemore
{
    public class TreasureInitializer : MonoBehaviour
    {
        private void Start()
        {
            GameObject playerObj = GameObject.Find("EdmundGrey");
            if (playerObj == null) playerObj = GameObject.Find("Player");
            if (playerObj == null) playerObj = GameObject.FindWithTag("Player");

            if (playerObj == null)
            {
                Debug.LogError("[TreasureInitializer] No se encontró al jugador para posicionar los tesoros.");
                return;
            }

            Vector3 playerPos = playerObj.transform.position;
            Debug.Log($"[Tesoros] Jugador en capa: {playerObj.layer} ({LayerMask.LayerToName(playerObj.layer)})");

            // --- DIAGNÓSTICO DE CARGA DE RECURSOS ---
            Sprite sDirect = Resources.Load<Sprite>("carta1");
            Sprite[] sAll = Resources.LoadAll<Sprite>("carta1");
            Texture2D tDirect = Resources.Load<Texture2D>("carta1");

            Debug.Log($"[Tesoros] Diagnóstico Recursos 'carta1':");
            Debug.Log($" - Sprite Directo: {(sDirect != null ? sDirect.name : "NULL")}");
            Debug.Log($" - Sprite All Count: {(sAll != null ? sAll.Length.ToString() : "NULL")}");
            if (sAll != null && sAll.Length > 0)
            {
                for (int i = 0; i < sAll.Length; i++)
                {
                    Debug.Log($"   * Sprite [{i}]: {sAll[i].name}");
                }
            }
            Debug.Log($" - Texture2D Directo: {(tDirect != null ? (tDirect.width + "x" + tDirect.height) : "NULL")}");
            // ----------------------------------------

            // Buscar todos los objetos en la escena activa
            var allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            List<GameObject> foundKeys = new List<GameObject>();
            List<GameObject> foundChests = new List<GameObject>();

            foreach (var obj in allObjects)
            {
                if (obj == null) continue;
                string nameLower = obj.name.ToLower();

                if (nameLower.Contains("initializer") || nameLower.Contains("manager")) continue;

                if (nameLower.Contains("llave") && nameLower.Contains("tesoro"))
                {
                    foundKeys.Add(obj);
                }
                else if (nameLower.Contains("cofre"))
                {
                    foundChests.Add(obj);
                }
            }

            foundKeys.Sort((a, b) => string.Compare(a.name, b.name));
            foundChests.Sort((a, b) => string.Compare(a.name, b.name));

            Debug.Log($"[TreasureInitializer] Detectados {foundKeys.Count} llaves y {foundChests.Count} cofres existentes en la escena.");

            // 1. Inicializar Llaves
            int keysToInit = Mathf.Max(3, foundKeys.Count);
            for (int i = 0; i < keysToInit; i++)
            {
                string keyName = "llave de tesoro" + (i + 1);
                GameObject keyObj = null;

                if (i < foundKeys.Count)
                {
                    keyObj = foundKeys[i];
                    
                    if (keyObj.GetComponent<SpriteRenderer>() == null) keyObj.AddComponent<SpriteRenderer>();
                    if (keyObj.GetComponent<BoxCollider2D>() == null) keyObj.AddComponent<BoxCollider2D>();
                    if (keyObj.GetComponent<TreasureKey>() == null) keyObj.AddComponent<TreasureKey>();

                    Debug.Log($"[TreasureInitializer] Vinculado script a llave existente: '{keyObj.name}' en posición {keyObj.transform.position} - Capa {keyObj.layer} ({LayerMask.LayerToName(keyObj.layer)})");
                }
                else
                {
                    Vector3 offset = Vector3.zero;
                    if (i == 0) offset = new Vector3(-4f, 2f, 0f);
                    else if (i == 1) offset = new Vector3(4f, 4f, 0f);
                    else if (i == 2) offset = new Vector3(-5f, -3f, 0f);

                    keyObj = new GameObject(keyName);
                    keyObj.transform.position = playerPos + offset;
                    keyObj.AddComponent<SpriteRenderer>();
                    keyObj.AddComponent<BoxCollider2D>();
                    keyObj.AddComponent<TreasureKey>();

                    Debug.Log($"[TreasureInitializer] Fallback: Creado '{keyName}' en {keyObj.transform.position} - Capa {keyObj.layer} ({LayerMask.LayerToName(keyObj.layer)})");
                }

                // Verificar matriz de colisiones de física 2D
                bool canCollide = !Physics2D.GetIgnoreLayerCollision(playerObj.layer, keyObj.layer);
                Debug.Log($"[Tesoros] ¿Colisiones habilitadas entre Jugador y Llave '{keyObj.name}'?: {canCollide}");
            }

            // 2. Inicializar Cofres
            int chestsToInit = Mathf.Max(3, foundChests.Count);
            for (int i = 0; i < chestsToInit; i++)
            {
                string chestName = "cofre" + (i + 1);
                GameObject chestObj = null;

                if (i < foundChests.Count)
                {
                    chestObj = foundChests[i];

                    if (chestObj.GetComponent<SpriteRenderer>() == null) chestObj.AddComponent<SpriteRenderer>();
                    if (chestObj.GetComponent<BoxCollider2D>() == null) chestObj.AddComponent<BoxCollider2D>();

                    var chestComponent = chestObj.GetComponent<TreasureChest>();
                    if (chestComponent == null)
                    {
                        chestComponent = chestObj.AddComponent<TreasureChest>();
                    }
                    chestComponent.cardIndex = i + 1;

                    Debug.Log($"[TreasureInitializer] Vinculado script a cofre existente: '{chestObj.name}' en posición {chestObj.transform.position} - Capa {chestObj.layer} ({LayerMask.LayerToName(chestObj.layer)})");
                }
                else
                {
                    Vector3 offset = Vector3.zero;
                    if (i == 0) offset = new Vector3(5f, -1f, 0f);
                    else if (i == 1) offset = new Vector3(-2f, -5f, 0f);
                    else if (i == 2) offset = new Vector3(3f, -4f, 0f);

                    chestObj = new GameObject(chestName);
                    chestObj.transform.position = playerPos + offset;
                    chestObj.AddComponent<SpriteRenderer>();
                    chestObj.AddComponent<BoxCollider2D>();

                    var chestComponent = chestObj.AddComponent<TreasureChest>();
                    chestComponent.cardIndex = i + 1;

                    Debug.Log($"[TreasureInitializer] Fallback: Creado '{chestName}' en {chestObj.transform.position} - Capa {chestObj.layer} ({LayerMask.LayerToName(chestObj.layer)})");
                }

                bool canCollide = !Physics2D.GetIgnoreLayerCollision(playerObj.layer, chestObj.layer);
                Debug.Log($"[Tesoros] ¿Colisiones habilitadas entre Jugador y Cofre '{chestObj.name}'?: {canCollide}");
            }
        }
    }
}
