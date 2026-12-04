using UnityEngine;

namespace Mossbound.UI
{
    [CreateAssetMenu(fileName = "GoldCounterStyle", menuName = "Mossbound/Gold Counter Style")]
    public class GoldCounterStyle : ScriptableObject
    {
        [SerializeField] private Sprite icon;
        [Tooltip("Part of the icon's texture to show, in pixels from the bottom-left. Zero size shows the whole sprite.")]
        [SerializeField] private Rect iconCrop;

        public Sprite Icon => icon;
        public Rect IconCrop => iconCrop;
    }
}
