using UnityEngine;

/// <summary>
/// Dynamic top-down 2.5D depth sorting based on object base/foot Y position.
/// Lower Y renders in front (higher sortingOrder), higher Y renders behind.
/// Works both in Play Mode and Edit Mode.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class YSortSprite : MonoBehaviour
{
    [Tooltip("Offset Y dari transform ke titik kaki/alas objek (0 untuk pivot bawah).")]
    [SerializeField] private float footYOffset = 0f;

    [Tooltip("Offset tambahan sortingOrder (0 untuk prop standar, +260 untuk kabut/kunang).")]
    [SerializeField] private int orderOffset = 0;

    [Tooltip("Skala ketelitian sorting per 1 unit dunia.")]
    [SerializeField] private int sortScale = 20;

    [Tooltip("Aktifkan untuk objek bergerak (Player, Enemy); matikan untuk prop statis agar hemat CPU.")]
    [SerializeField] private bool updateEveryFrame = false;

    private SpriteRenderer cachedSR;

    private void Awake()
    {
        cachedSR = GetComponent<SpriteRenderer>();
        ApplySort();
    }

    private void OnEnable()
    {
        if (cachedSR == null) cachedSR = GetComponent<SpriteRenderer>();
        ApplySort();
    }

    private void OnValidate()
    {
        if (cachedSR == null) cachedSR = GetComponent<SpriteRenderer>();
        ApplySort();
    }

    private void LateUpdate()
    {
        if (updateEveryFrame || !Application.isPlaying)
            ApplySort();
    }

    public void Configure(float footOffset, int extraOrder, bool dynamicUpdate)
    {
        footYOffset = footOffset;
        orderOffset = extraOrder;
        updateEveryFrame = dynamicUpdate;
        if (cachedSR == null) cachedSR = GetComponent<SpriteRenderer>();
        ApplySort();
    }

    public void ApplySort()
    {
        if (cachedSR == null) return;
        float footY = transform.position.y + footYOffset;
        cachedSR.sortingOrder = orderOffset + Mathf.RoundToInt(-footY * sortScale);
    }
}
