using UnityEngine;

namespace Essential.Menus
{
    /// <summary>
    /// Slants a graphic's mesh sideways: the parallelogram panels and bars of
    /// Persona and Smash, from ordinary rectangles. By default the angle comes from
    /// the theme, so a "simple" theme with 0 degrees renders the same screens square.
    ///
    /// Works on Images and other uGUI graphics. TextMeshPro builds its own mesh, so
    /// lean text with the theme's italic font style instead.
    /// </summary>
    [RequireComponent(typeof(UnityEngine.UI.Graphic))]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [AddComponentMenu("Essential/Menu/Menu Skew")]
    public sealed class MenuSkew : UnityEngine.UI.BaseMeshEffect
    {
        [Tooltip("Use the theme's skew. Turn off to give this graphic its own angle.")]
        [SerializeField] bool _useThemeSkew = true;

        [Range(-60f, 60f)]
        [SerializeField] float _degrees = -12f;

        protected override void OnEnable()
        {
            base.OnEnable();
            MenuStack.ThemeChanged += Refresh;
        }

        protected override void OnDisable()
        {
            MenuStack.ThemeChanged -= Refresh;
            base.OnDisable();
        }

        public override void ModifyMesh(UnityEngine.UI.VertexHelper vertices)
        {
            if (!IsActive()) return;

            float degrees = _useThemeSkew ? ThemeDegrees() : _degrees;
            if (Mathf.Approximately(degrees, 0f)) return;

            // Shear around the vertical centre, so the shape leans in place rather
            // than sliding sideways as it slants.
            float shear = Mathf.Tan(degrees * Mathf.Deg2Rad);
            float centreY = ((RectTransform)transform).rect.center.y;

            var vertex = new UIVertex();
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                vertex.position.x += (vertex.position.y - centreY) * shear;
                vertices.SetUIVertex(vertex, i);
            }
        }

        void Refresh()
        {
            if (graphic != null) graphic.SetVerticesDirty();
        }

        static float ThemeDegrees()
        {
            var theme = Application.isPlaying ? MenuStack.Theme : Resources.Load<MenuTheme>(MenuTheme.ResourcePath);
            return theme != null ? theme.SkewDegrees : 0f;
        }
    }
}
