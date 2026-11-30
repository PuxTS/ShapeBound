using System;
using UnityEngine;

public class WallBreaker : MonoBehaviour
{
    [SerializeField, Tooltip("Unique to this wall placement. Scene instances receive an ID automatically.")]
    private string wallId;
    [SerializeField] private AudioClip breakSound;
    [SerializeField, Range(0f, 1f)] private float breakVolume = 1f;

    private bool isBroken;

    private void Start()
    {
        if (string.IsNullOrWhiteSpace(wallId))
        {
            Debug.LogError("[WallBreaker] This wall has no persistence ID.", this);
            return;
        }

        PlayerData_Manager manager = PlayerData_Manager.Instance;
        if (manager == null)
        {
            Debug.LogError("[WallBreaker] No PlayerData_Manager found; broken wall persistence is unavailable.", this);
            return;
        }

        if (manager.IsWallBroken(wallId))
        {
            isBroken = true;
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isBroken) return;

        Shapeshifter shapeshifter = collision.collider.GetComponentInParent<Shapeshifter>();
        if (shapeshifter != null && shapeshifter.CurrentForm == ShapeForm.Box)
        {
            isBroken = true;
            PlayerData_Manager manager = PlayerData_Manager.Instance;
            if (manager == null)
                Debug.LogError("[WallBreaker] No PlayerData_Manager found to save this broken wall.", this);
            else
                manager.MarkWallBroken(wallId);

            if (breakSound != null)
            {
                AudioSource.PlayClipAtPoint(breakSound, transform.position, breakVolume);
            }

            Destroy(gameObject);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!string.IsNullOrWhiteSpace(wallId) || UnityEditor.PrefabUtility.IsPartOfPrefabAsset(gameObject))
            return;

        wallId = Guid.NewGuid().ToString("N");
        UnityEditor.EditorUtility.SetDirty(this);
        if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(gameObject))
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
        if (gameObject.scene.IsValid())
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif
}
