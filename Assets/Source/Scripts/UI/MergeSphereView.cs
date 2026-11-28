using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class MergeSphereView : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private SphereSpec _spec;
        private int _cell;
        private RectTransform _rect;
        private MergeScreen _owner;
        private Image _image;
        private TMP_Text _label;
        private bool _selected;

        public SphereSpec Spec => _spec;

        public int Cell
        {
            get => _cell;
            set => _cell = value;
        }

        public RectTransform Rect => _rect;

        public void Setup(MergeScreen screen, Image img, TMP_Text text, RectTransform rt)
        {
            _owner = screen;
            _image = img;
            _label = text;
            _rect = rt;
        }

        public void SetSpec(SphereSpec s)
        {
            _spec = s;
            if (s.IsBombItem)
            {
                _label.color = Color.white;
                _label.text = "БОМБА";
                ApplyColor();
                return;
            }

            _label.color = MergeScreen.TextColor;
            string t = Boulder.Format(s.Hp);
            if (s.IsBomb) t += "\n<size=45%>БОМБА</size>";
            if (s.HasBonus) t += "\n<size=55%><color=#5A2D00>" + s.BonusText + "</color></size>";
            _label.text = t;
            ApplyColor();
        }

        public void SetSelected(bool value)
        {
            _selected = value;
            _rect.localScale = Vector3.one * (value ? 1.12f : 1f);
            ApplyColor();
        }

        void ApplyColor()
        {
            Color c = _spec.IsBombItem ? MergeScreen.BombItemColor
                    : _spec.IsBomb ? Boulder.BombColor(_spec.Hp)
                    : MergeScreen.TierColor(_spec.Tier);
            _image.color = _selected ? Color.Lerp(c, Color.white, 0.45f) : c;
        }

        public void OnBeginDrag(PointerEventData e) { _owner.BeginDrag(this, e); }
        public void OnDrag(PointerEventData e) { _owner.Drag(this, e); }
        public void OnEndDrag(PointerEventData e) { _owner.EndDrag(this, e); }
        public void OnPointerClick(PointerEventData e) { _owner.Click(this, e); }
    }
}
