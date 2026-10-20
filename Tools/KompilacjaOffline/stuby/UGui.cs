// Minimal reference stub of com.unity.ugui public API for offline type-checking only.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace UnityEngine.EventSystems
{
    public abstract class UIBehaviour : MonoBehaviour
    {
        protected virtual void Awake() { } protected virtual void OnEnable() { } protected virtual void Start() { }
        protected virtual void OnDisable() { } protected virtual void OnDestroy() { }
        public virtual bool IsActive() => true;
        protected virtual void OnRectTransformDimensionsChange() { }
        protected virtual void OnTransformParentChanged() { }
        protected virtual void OnCanvasGroupChanged() { }
        protected virtual void OnValidate() { }
        protected virtual void Reset() { }
        public bool IsDestroyed() => false;
    }
    public interface IEventSystemHandler { }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData eventData); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData eventData); }
    public interface IPointerClickHandler : IEventSystemHandler { void OnPointerClick(PointerEventData eventData); }
    public interface IPointerEnterHandler : IEventSystemHandler { void OnPointerEnter(PointerEventData eventData); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData eventData); }
    public interface IBeginDragHandler : IEventSystemHandler { void OnBeginDrag(PointerEventData eventData); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData eventData); }
    public interface IEndDragHandler : IEventSystemHandler { void OnEndDrag(PointerEventData eventData); }
    public interface IInitializePotentialDragHandler : IEventSystemHandler { void OnInitializePotentialDrag(PointerEventData eventData); }
    public interface IScrollHandler : IEventSystemHandler { void OnScroll(PointerEventData eventData); }
    public interface ISubmitHandler : IEventSystemHandler { void OnSubmit(BaseEventData eventData); }
    public interface ISelectHandler : IEventSystemHandler { void OnSelect(BaseEventData eventData); }
    public interface IDeselectHandler : IEventSystemHandler { void OnDeselect(BaseEventData eventData); }
    public class AbstractEventData { public virtual void Use() { } public virtual void Reset() { } public virtual bool used => false; }
    public class BaseEventData : AbstractEventData
    {
        public BaseEventData(EventSystem eventSystem) { }
        public BaseInputModule currentInputModule => null;
        public GameObject selectedObject { get; set; }
    }
    public class PointerEventData : BaseEventData
    {
        public enum InputButton { Left = 0, Right = 1, Middle = 2 }
        public PointerEventData(EventSystem eventSystem) : base(eventSystem) { }
        public Vector2 position { get; set; }
        public Vector2 delta { get; set; }
        public Vector2 pressPosition { get; set; }
        public int pointerId { get; set; }
        public int clickCount { get; set; }
        public float clickTime { get; set; }
        public bool dragging { get; set; }
        public bool eligibleForClick { get; set; }
        public InputButton button { get; set; }
        public Vector2 scrollDelta { get; set; }
        public GameObject pointerEnter { get; set; }
        public GameObject pointerPress { get; set; }
        public GameObject rawPointerPress { get; set; }
        public GameObject pointerDrag { get; set; }
        public GameObject pointerClick { get; set; }
        public Camera pressEventCamera => null;
        public Camera enterEventCamera => null;
        public RaycastResult pointerCurrentRaycast { get; set; }
        public RaycastResult pointerPressRaycast { get; set; }
        public List<GameObject> hovered = new List<GameObject>();
    }
    public struct RaycastResult
    {
        public GameObject gameObject { get; set; }
        public BaseRaycaster module;
        public float distance, index; public int depth, sortingLayer, sortingOrder;
        public Vector3 worldPosition, worldNormal; public Vector2 screenPosition; public int displayIndex;
        public bool isValid => false;
        public void Clear() { }
    }
    public abstract class BaseRaycaster : UIBehaviour
    {
        public abstract void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList);
        public abstract Camera eventCamera { get; }
        public virtual int sortOrderPriority => 0; public virtual int renderOrderPriority => 0;
    }
    public abstract class BaseInputModule : UIBehaviour { public BaseInput input => null; public virtual void Process() { } }
    public class BaseInput : UIBehaviour { public virtual int touchCount => 0; public virtual Touch GetTouch(int index) => default; public virtual Vector2 mousePosition => default; public virtual bool GetMouseButton(int b) => false; public virtual bool GetMouseButtonDown(int b) => false; public virtual bool GetMouseButtonUp(int b) => false; public virtual bool touchSupported => false; }
    public class PointerInputModule : BaseInputModule { }
    public class StandaloneInputModule : PointerInputModule { }
    public class EventSystem : UIBehaviour
    {
        public static EventSystem current { get; set; }
        public GameObject currentSelectedGameObject => null;
        public GameObject firstSelectedGameObject { get; set; }
        public bool sendNavigationEvents { get; set; }
        public int pixelDragThreshold { get; set; }
        public BaseInputModule currentInputModule => null;
        public bool alreadySelecting => false;
        public void SetSelectedGameObject(GameObject selected) { }
        public void SetSelectedGameObject(GameObject selected, BaseEventData pointer) { }
        public void RaycastAll(PointerEventData eventData, List<RaycastResult> raycastResults) { }
        public bool IsPointerOverGameObject() => false;
        public bool IsPointerOverGameObject(int pointerId) => false;
        public void UpdateModules() { }
    }
    public static class ExecuteEvents
    {
        public delegate void EventFunction<T1>(T1 handler, BaseEventData eventData);
        public static EventFunction<IPointerClickHandler> pointerClickHandler => null;
        public static EventFunction<IPointerDownHandler> pointerDownHandler => null;
        public static EventFunction<IPointerUpHandler> pointerUpHandler => null;
        public static EventFunction<IPointerEnterHandler> pointerEnterHandler => null;
        public static EventFunction<IPointerExitHandler> pointerExitHandler => null;
        public static EventFunction<ISubmitHandler> submitHandler => null;
        public static EventFunction<IBeginDragHandler> beginDragHandler => null;
        public static EventFunction<IDragHandler> dragHandler => null;
        public static EventFunction<IEndDragHandler> endDragHandler => null;
        public static bool Execute<T>(GameObject target, BaseEventData eventData, EventFunction<T> functor) where T : IEventSystemHandler => false;
        public static GameObject ExecuteHierarchy<T>(GameObject root, BaseEventData eventData, EventFunction<T> callbackFunction) where T : IEventSystemHandler => null;
        public static GameObject GetEventHandler<T>(GameObject root) where T : IEventSystemHandler => null;
        public static bool CanHandleEvent<T>(GameObject go) where T : IEventSystemHandler => false;
    }
    public class EventTrigger : MonoBehaviour { }
    public class PhysicsRaycaster : BaseRaycaster { public override void Raycast(PointerEventData e, List<RaycastResult> r) { } public override Camera eventCamera => null; }
    public class Physics2DRaycaster : PhysicsRaycaster { }
}

namespace UnityEngine.UI
{
    using UnityEngine.EventSystems;
    public interface ICanvasElement { void Rebuild(CanvasUpdate executing); Transform transform { get; } void LayoutComplete(); void GraphicUpdateComplete(); bool IsDestroyed(); }
    public enum CanvasUpdate { Prelayout = 0, Layout = 1, PostLayout = 2, PreRender = 3, LatePreRender = 4, MaxUpdateValue = 5 }
    public interface IMaskable { void RecalculateMasking(); }
    public interface IClippable { }
    public interface IMaterialModifier { Material GetModifiedMaterial(Material baseMaterial); }
    public interface IMeshModifier { void ModifyMesh(Mesh mesh); void ModifyMesh(VertexHelper verts); }
    public interface ILayoutElement { void CalculateLayoutInputHorizontal(); void CalculateLayoutInputVertical(); float minWidth { get; } float preferredWidth { get; } float flexibleWidth { get; } float minHeight { get; } float preferredHeight { get; } float flexibleHeight { get; } int layoutPriority { get; } }
    public interface ILayoutIgnorer { bool ignoreLayout { get; } }
    public class VertexHelper : IDisposable
    {
        public VertexHelper() { } public VertexHelper(Mesh m) { }
        public int currentVertCount => 0; public int currentIndexCount => 0;
        public void Clear() { } public void Dispose() { }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0) { }
        public void AddVert(Vector3 position, Color32 color, Vector4 uv0, Vector4 uv1, Vector3 normal, Vector4 tangent) { }
        public void AddVert(UIVertex v) { }
        public void AddTriangle(int idx0, int idx1, int idx2) { }
        public void AddUIVertexQuad(UIVertex[] verts) { }
        public void PopulateUIVertex(ref UIVertex vertex, int i) { }
        public void SetUIVertex(UIVertex vertex, int i) { }
        public void FillMesh(Mesh mesh) { }
        public void GetUIVertexStream(List<UIVertex> stream) { }
        public void AddUIVertexTriangleStream(List<UIVertex> verts) { }
        public void AddUIVertexStream(List<UIVertex> verts, List<int> indices) { }
    }
    public abstract class Graphic : UIBehaviour, ICanvasElement
    {
        public static Material defaultGraphicMaterial => null;
        public virtual Color color { get; set; }
        public virtual bool raycastTarget { get; set; }
        public Vector4 raycastPadding { get; set; }
        public int depth => 0;
        public RectTransform rectTransform => null;
        public Canvas canvas => null;
        public CanvasRenderer canvasRenderer => null;
        public virtual Material defaultMaterial => null;
        public virtual Material material { get; set; }
        public virtual Material materialForRendering => null;
        public virtual Texture mainTexture => null;
        public virtual void SetAllDirty() { } public virtual void SetLayoutDirty() { } public virtual void SetVerticesDirty() { } public virtual void SetMaterialDirty() { }
        public virtual void Rebuild(CanvasUpdate update) { } public virtual void LayoutComplete() { } public virtual void GraphicUpdateComplete() { }
        protected virtual void OnPopulateMesh(VertexHelper vh) { }
        public virtual void SetNativeSize() { }
        public virtual bool Raycast(Vector2 sp, Camera eventCamera) => false;
        public Vector2 PixelAdjustPoint(Vector2 point) => point;
        public Rect GetPixelAdjustedRect() => default;
        public virtual void CrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha) { }
        public virtual void CrossFadeColor(Color targetColor, float duration, bool ignoreTimeScale, bool useAlpha, bool useRGB) { }
        public virtual void CrossFadeAlpha(float alpha, float duration, bool ignoreTimeScale) { }
        public void RegisterDirtyVerticesCallback(UnityAction action) { }
        protected virtual void UpdateGeometry() { } protected virtual void UpdateMaterial() { }
        protected Material m_Material; protected Color m_Color = Color.white;
        protected static Mesh workerMesh => null;
    }
    public abstract class MaskableGraphic : Graphic, IMaterialModifier, IMaskable, IClippable
    {
        public bool maskable { get; set; }
        public bool isMaskingGraphic { get; set; }
        public UnityEngine.UI.MaskableGraphic.CullStateChangedEvent onCullStateChanged = new CullStateChangedEvent();
        public class CullStateChangedEvent : UnityEvent<bool> { }
        public virtual Material GetModifiedMaterial(Material baseMaterial) => baseMaterial;
        public virtual void RecalculateMasking() { } public virtual void RecalculateClipping() { }
        public virtual void Cull(Rect clipRect, bool validRect) { }
        public virtual void SetClipRect(Rect clipRect, bool validRect) { }
        public virtual void SetClipSoftness(Vector2 clipSoftness) { }
    }
    public class Image : MaskableGraphic, ILayoutElement
    {
        public enum Type { Simple = 0, Sliced = 1, Tiled = 2, Filled = 3 }
        public enum FillMethod { Horizontal = 0, Vertical = 1, Radial90 = 2, Radial180 = 3, Radial360 = 4 }
        public enum OriginHorizontal { Left = 0, Right = 1 }
        public enum OriginVertical { Bottom = 0, Top = 1 }
        public enum Origin90 { BottomLeft = 0, TopLeft = 1, TopRight = 2, BottomRight = 3 }
        public enum Origin180 { Bottom = 0, Left = 1, Top = 2, Right = 3 }
        public enum Origin360 { Bottom = 0, Right = 1, Top = 2, Left = 3 }
        public Sprite sprite { get; set; }
        public Sprite overrideSprite { get; set; }
        public Type type { get; set; }
        public bool preserveAspect { get; set; }
        public bool fillCenter { get; set; }
        public FillMethod fillMethod { get; set; }
        public float fillAmount { get; set; }
        public bool fillClockwise { get; set; }
        public int fillOrigin { get; set; }
        public float alphaHitTestMinimumThreshold { get; set; }
        public bool useSpriteMesh { get; set; }
        public float pixelsPerUnitMultiplier { get; set; }
        public float pixelsPerUnit => 100;
        public bool hasBorder => false;
        public virtual void CalculateLayoutInputHorizontal() { } public virtual void CalculateLayoutInputVertical() { }
        public virtual float minWidth => 0; public virtual float preferredWidth => 0; public virtual float flexibleWidth => -1;
        public virtual float minHeight => 0; public virtual float preferredHeight => 0; public virtual float flexibleHeight => -1;
        public virtual int layoutPriority => 0;
    }
    public class RawImage : MaskableGraphic
    {
        public Texture texture { get; set; }
        public Rect uvRect { get; set; }
    }
    public class Text : MaskableGraphic, ILayoutElement
    {
        public virtual string text { get; set; }
        public Font font { get; set; }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public float lineSpacing { get; set; }
        public bool supportRichText { get; set; }
        public bool resizeTextForBestFit { get; set; }
        public int resizeTextMinSize { get; set; }
        public int resizeTextMaxSize { get; set; }
        public TextAnchor alignment { get; set; }
        public bool alignByGeometry { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
        public TextGenerator cachedTextGenerator => null;
        public TextGenerator cachedTextGeneratorForLayout => null;
        public float pixelsPerUnit => 1;
        public TextGenerationSettings GetGenerationSettings(Vector2 extents) => default;
        public void FontTextureChanged() { }
        public virtual void CalculateLayoutInputHorizontal() { } public virtual void CalculateLayoutInputVertical() { }
        public virtual float minWidth => 0; public virtual float preferredWidth => 0; public virtual float flexibleWidth => -1;
        public virtual float minHeight => 0; public virtual float preferredHeight => 0; public virtual float flexibleHeight => -1;
        public virtual int layoutPriority => 0;
    }
    public abstract class BaseMeshEffect : UIBehaviour, IMeshModifier
    {
        protected Graphic graphic => null;
        public virtual void ModifyMesh(Mesh mesh) { }
        public abstract void ModifyMesh(VertexHelper vh);
    }
    public class Shadow : BaseMeshEffect
    {
        public Color effectColor { get; set; }
        public Vector2 effectDistance { get; set; }
        public bool useGraphicAlpha { get; set; }
        public override void ModifyMesh(VertexHelper vh) { }
    }
    public class Outline : Shadow { }
    public class PositionAsUV1 : BaseMeshEffect { public override void ModifyMesh(VertexHelper vh) { } }
    [Serializable]
    public struct ColorBlock
    {
        public static ColorBlock defaultColorBlock => default;
        public Color normalColor { get; set; } public Color highlightedColor { get; set; } public Color pressedColor { get; set; }
        public Color selectedColor { get; set; } public Color disabledColor { get; set; }
        public float colorMultiplier { get; set; } public float fadeDuration { get; set; }
    }
    [Serializable]
    public struct SpriteState
    {
        public Sprite highlightedSprite { get; set; } public Sprite pressedSprite { get; set; }
        public Sprite selectedSprite { get; set; } public Sprite disabledSprite { get; set; }
    }
    [Serializable]
    public struct Navigation
    {
        public enum Mode { None = 0, Horizontal = 1, Vertical = 2, Automatic = 3, Explicit = 4 }
        public Mode mode { get; set; }
        public static Navigation defaultNavigation => default;
        public Selectable selectOnUp { get; set; } public Selectable selectOnDown { get; set; } public Selectable selectOnLeft { get; set; } public Selectable selectOnRight { get; set; }
    }
    public class AnimationTriggers { public string normalTrigger { get; set; } public string pressedTrigger { get; set; } }
    public class Selectable : UIBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public enum Transition { None = 0, ColorTint = 1, SpriteSwap = 2, Animation = 3 }
        protected enum SelectionState { Normal = 0, Highlighted = 1, Pressed = 2, Selected = 3, Disabled = 4 }
        public static Selectable[] allSelectablesArray => new Selectable[0];
        public static int allSelectableCount => 0;
        public static int AllSelectablesNoAlloc(Selectable[] selectables) => 0;
        public bool interactable { get; set; }
        public Transition transition { get; set; }
        public ColorBlock colors { get; set; }
        public SpriteState spriteState { get; set; }
        public Navigation navigation { get; set; }
        public AnimationTriggers animationTriggers { get; set; }
        public Graphic targetGraphic { get; set; }
        public Image image { get; set; }
        public Animator animator => null;
        public virtual bool IsInteractable() => true;
        public virtual void Select() { }
        protected virtual void DoStateTransition(SelectionState state, bool instant) { }
        protected SelectionState currentSelectionState => SelectionState.Normal;
        protected bool IsPressed() => false; protected bool IsHighlighted() => false;
        public virtual void OnPointerDown(PointerEventData eventData) { } public virtual void OnPointerUp(PointerEventData eventData) { }
        public virtual void OnPointerEnter(PointerEventData eventData) { } public virtual void OnPointerExit(PointerEventData eventData) { }
        public virtual void OnSelect(BaseEventData eventData) { } public virtual void OnDeselect(BaseEventData eventData) { }
        public virtual Selectable FindSelectableOnUp() => null; public virtual Selectable FindSelectableOnDown() => null;
    }
    public class Button : Selectable, IPointerClickHandler, ISubmitHandler
    {
        [Serializable] public class ButtonClickedEvent : UnityEvent { }
        public ButtonClickedEvent onClick { get; set; } = new ButtonClickedEvent();
        public virtual void OnPointerClick(PointerEventData eventData) { }
        public virtual void OnSubmit(BaseEventData eventData) { }
    }
    public class Toggle : Selectable, IPointerClickHandler, ISubmitHandler
    {
        public enum ToggleTransition { None = 0, Fade = 1 }
        [Serializable] public class ToggleEvent : UnityEvent<bool> { }
        public ToggleEvent onValueChanged = new ToggleEvent();
        public bool isOn { get; set; }
        public Graphic graphic;
        public ToggleGroup group { get; set; }
        public ToggleTransition toggleTransition;
        public void SetIsOnWithoutNotify(bool value) { }
        public virtual void OnPointerClick(PointerEventData eventData) { } public virtual void OnSubmit(BaseEventData eventData) { }
    }
    public class ToggleGroup : UIBehaviour { public bool allowSwitchOff { get; set; } public void SetAllTogglesOff(bool sendCallback = true) { } }
    public class Slider : Selectable, IDragHandler, IInitializePotentialDragHandler
    {
        public enum Direction { LeftToRight = 0, RightToLeft = 1, BottomToTop = 2, TopToBottom = 3 }
        [Serializable] public class SliderEvent : UnityEvent<float> { }
        public SliderEvent onValueChanged { get; set; } = new SliderEvent();
        public float value { get; set; } public float minValue { get; set; } public float maxValue { get; set; }
        public float normalizedValue { get; set; } public bool wholeNumbers { get; set; }
        public RectTransform fillRect { get; set; } public RectTransform handleRect { get; set; }
        public Direction direction { get; set; }
        public void SetValueWithoutNotify(float input) { }
        public virtual void OnDrag(PointerEventData eventData) { } public virtual void OnInitializePotentialDrag(PointerEventData eventData) { }
    }
    public class Scrollbar : Selectable { public float value { get; set; } public float size { get; set; } }
    public class ScrollRect : UIBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IEndDragHandler, IDragHandler, IScrollHandler
    {
        public enum MovementType { Unrestricted = 0, Elastic = 1, Clamped = 2 }
        public enum ScrollbarVisibility { Permanent = 0, AutoHide = 1, AutoHideAndExpandViewport = 2 }
        [Serializable] public class ScrollRectEvent : UnityEvent<Vector2> { }
        public RectTransform content { get; set; }
        public RectTransform viewport { get; set; }
        public bool horizontal { get; set; } public bool vertical { get; set; }
        public MovementType movementType { get; set; }
        public float elasticity { get; set; } public bool inertia { get; set; } public float decelerationRate { get; set; } public float scrollSensitivity { get; set; }
        public Scrollbar horizontalScrollbar { get; set; } public Scrollbar verticalScrollbar { get; set; }
        public ScrollbarVisibility horizontalScrollbarVisibility { get; set; } public ScrollbarVisibility verticalScrollbarVisibility { get; set; }
        public ScrollRectEvent onValueChanged { get; set; } = new ScrollRectEvent();
        public Vector2 velocity { get; set; }
        public Vector2 normalizedPosition { get; set; }
        public float horizontalNormalizedPosition { get; set; } public float verticalNormalizedPosition { get; set; }
        public void StopMovement() { }
        public virtual void OnInitializePotentialDrag(PointerEventData eventData) { } public virtual void OnBeginDrag(PointerEventData eventData) { }
        public virtual void OnEndDrag(PointerEventData eventData) { } public virtual void OnDrag(PointerEventData eventData) { } public virtual void OnScroll(PointerEventData data) { }
        public virtual void Rebuild(CanvasUpdate executing) { }
    }
    public class Mask : UIBehaviour { public bool showMaskGraphic { get; set; } public Graphic graphic => null; public RectTransform rectTransform => null; }
    public class RectMask2D : UIBehaviour { public Vector4 padding { get; set; } public Vector2Int softness { get; set; } }
    public class CanvasScaler : UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize = 0, ScaleWithScreenSize = 1, ConstantPhysicalSize = 2 }
        public enum ScreenMatchMode { MatchWidthOrHeight = 0, Expand = 1, Shrink = 2 }
        public ScaleMode uiScaleMode { get; set; }
        public Vector2 referenceResolution { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; }
        public float matchWidthOrHeight { get; set; }
        public float scaleFactor { get; set; }
        public float referencePixelsPerUnit { get; set; }
        public float dynamicPixelsPerUnit { get; set; }
    }
    public class GraphicRaycaster : BaseRaycaster
    {
        public enum BlockingObjects { None = 0, TwoD = 1, ThreeD = 2, All = 3 }
        public bool ignoreReversedGraphics { get; set; }
        public BlockingObjects blockingObjects { get; set; }
        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList) { }
        public override Camera eventCamera => null;
    }
    public abstract class LayoutGroup : UIBehaviour, ILayoutElement
    {
        public RectOffset padding { get; set; }
        public TextAnchor childAlignment { get; set; }
        public virtual void CalculateLayoutInputHorizontal() { } public virtual void CalculateLayoutInputVertical() { }
        public virtual float minWidth => 0; public virtual float preferredWidth => 0; public virtual float flexibleWidth => -1;
        public virtual float minHeight => 0; public virtual float preferredHeight => 0; public virtual float flexibleHeight => -1;
        public virtual int layoutPriority => 0;
        public abstract void SetLayoutHorizontal(); public abstract void SetLayoutVertical();
    }
    public abstract class HorizontalOrVerticalLayoutGroup : LayoutGroup
    {
        public float spacing { get; set; }
        public bool childForceExpandWidth { get; set; } public bool childForceExpandHeight { get; set; }
        public bool childControlWidth { get; set; } public bool childControlHeight { get; set; }
        public bool childScaleWidth { get; set; } public bool childScaleHeight { get; set; }
        public bool reverseArrangement { get; set; }
        public override void SetLayoutHorizontal() { } public override void SetLayoutVertical() { }
    }
    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class GridLayoutGroup : LayoutGroup
    {
        public enum Corner { UpperLeft = 0, UpperRight = 1, LowerLeft = 2, LowerRight = 3 }
        public enum Axis { Horizontal = 0, Vertical = 1 }
        public enum Constraint { Flexible = 0, FixedColumnCount = 1, FixedRowCount = 2 }
        public Vector2 cellSize { get; set; } public Vector2 spacing { get; set; }
        public Corner startCorner { get; set; } public Axis startAxis { get; set; } public Constraint constraint { get; set; } public int constraintCount { get; set; }
        public override void SetLayoutHorizontal() { } public override void SetLayoutVertical() { }
    }
    public class LayoutElement : UIBehaviour, ILayoutElement, ILayoutIgnorer
    {
        public virtual bool ignoreLayout { get; set; }
        public virtual void CalculateLayoutInputHorizontal() { } public virtual void CalculateLayoutInputVertical() { }
        public virtual float minWidth { get; set; } public virtual float preferredWidth { get; set; } public virtual float flexibleWidth { get; set; }
        public virtual float minHeight { get; set; } public virtual float preferredHeight { get; set; } public virtual float flexibleHeight { get; set; }
        public virtual int layoutPriority { get; set; }
    }
    public class ContentSizeFitter : UIBehaviour
    {
        public enum FitMode { Unconstrained = 0, MinSize = 1, PreferredSize = 2 }
        public FitMode horizontalFit { get; set; } public FitMode verticalFit { get; set; }
    }
    public class AspectRatioFitter : UIBehaviour
    {
        public enum AspectMode { None = 0, WidthControlsHeight = 1, HeightControlsWidth = 2, FitInParent = 3, EnvelopeParent = 4 }
        public AspectMode aspectMode { get; set; } public float aspectRatio { get; set; }
    }
    public static class LayoutRebuilder
    {
        public static void ForceRebuildLayoutImmediate(RectTransform layoutRoot) { }
        public static void MarkLayoutForRebuild(RectTransform rect) { }
    }
    public static class LayoutUtility
    {
        public static float GetPreferredWidth(RectTransform rect) => 0; public static float GetPreferredHeight(RectTransform rect) => 0;
        public static float GetMinWidth(RectTransform rect) => 0; public static float GetMinHeight(RectTransform rect) => 0;
    }
    public class CanvasUpdateRegistry { public static CanvasUpdateRegistry instance => null; public static bool IsRebuildingLayout() => false; public static bool IsRebuildingGraphics() => false; }
    public class InputField : Selectable
    {
        public string text { get; set; }
        [Serializable] public class SubmitEvent : UnityEvent<string> { }
        [Serializable] public class OnChangeEvent : UnityEvent<string> { }
        public SubmitEvent onEndEdit { get; set; } = new SubmitEvent();
        public OnChangeEvent onValueChanged { get; set; } = new OnChangeEvent();
        public Text textComponent { get; set; }
        public Graphic placeholder { get; set; }
        public int characterLimit { get; set; }
    }
    public class Dropdown : Selectable { public int value { get; set; } }
    public static class DefaultControls { }
    public static class FontUpdateTracker { }
}
