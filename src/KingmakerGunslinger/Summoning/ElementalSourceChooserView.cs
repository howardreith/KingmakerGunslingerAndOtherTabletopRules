using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.UI;
using Kingmaker.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KingmakerGunslinger.Summoning
{
    // Transient UI only. No Blueprint, action-bar settings or saved object is
    // created. All source rows hold the real native mechanism and AbilityData.
    internal sealed class ElementalSourceChooserView : MonoBehaviour, ICancelHandler
    {
        private static ElementalSourceChooserView _owned;
        private ElementalChooserSession _session;
        private ElementalSourceSelection<ElementalNativeSource> _selection;
        private RectTransform _panel, _species, _sources;
        private TextMeshProUGUI _status;
        private Button _cast;
        private int _rank;
        private string _creature;
        private GameObject _previousSelection;
        private bool _closing;
        // One process-wide lease: a release that could not be verified stays
        // recorded with its exact keyboard context after the view is gone.
        private static readonly ElementalKeyboardLease Lease=new ElementalKeyboardLease();
        internal static bool LastKeyboardRestored {get{return Lease.Restored;}}
        internal static bool KeyboardReleaseUnresolved {get{return Lease.Unresolved;}}
        internal static string KeyboardOutcome {get{return Lease.Outcome;}}
        internal static bool KeyboardGuardHeld {get{return _owned!=null&&Lease.Held;}}
        private readonly Dictionary<int,Button> _rankButtons=new Dictionary<int,Button>();
        private readonly Dictionary<string,Button> _elementButtons=new Dictionary<string,Button>();
        private readonly Dictionary<ElementalNativeSource,Button> _sourceButtons=new Dictionary<ElementalNativeSource,Button>();

        internal static bool IsOpen { get { return _owned != null; } }
        internal static ElementalChooserSession CurrentSession { get { return _owned == null ? null : _owned._session; } }
        internal static RectTransform RenderedPanel {get{return _owned==null?null:_owned._panel;}}
        internal static string[] RenderedText {get{return _owned==null?new string[0]:_owned.GetComponentsInChildren<TextMeshProUGUI>(false)
            .Where(value=>value.gameObject.activeInHierarchy).Select(value=>value.text).ToArray();}}
        internal static ElementalSourceSelection<ElementalNativeSource> Selection
        { get { return _owned == null ? null : _owned._selection; } }

        internal static void Open(ElementalChooserSession session)
        {
            // An open view releases its own count first. Whether that release
            // verified is recorded by the lease and judged by Admit below; a
            // stale failure no longer refuses a fresh, provably free context.
            CloseOwned("reopen");
            bool current=session!=null && session.Current;
            bool surface=current && session.Sources.Count>0 && session.Owner.gameObject.activeInHierarchy &&
                EventSystem.current!=null && EventSystem.current.currentInputModule!=null;
            string reason;
            var route=ElementalChooserGate.Launcher(current,Game.Instance.IsControllerGamepad,ElementalSourceChooserRuntime.ModeName,
                surface,current?KeyboardRefusal():null,out reason);
            if(route==ElementalLauncherRoute.Stale)
            { ElementalSourceChooserRuntime.Outcome="preserve-native-input:"+reason; return; }
            if(route==ElementalLauncherRoute.NativeRows)
            { ElementalSourceChooserRuntime.RequestNativeRows(session,reason); return; }
            GameObject root=null;
            try
            {
                foreach(var source in session.Sources)source.CaptureDebitPreparation();
                root=new GameObject("KMG_ElementalSourceChooser",typeof(RectTransform),typeof(Image));
                var rect=(RectTransform)root.transform;
                rect.SetParent(session.Canvas.rootCanvas.transform,false);
                rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
                root.GetComponent<Image>().color=new Color(0,0,0,.78f);
                var view=root.AddComponent<ElementalSourceChooserView>();_owned=view;
                view._session=session;
                view._selection=new ElementalSourceSelection<ElementalNativeSource>(session.Sources,
                    ()=>session.Current,source=>ElementalSourceChooserRuntime.Validate(session,source),
                    source=>ElementalSourceChooserRuntime.Dispatch(session,source));
                view._previousSelection=EventSystem.current.currentSelectedGameObject;
                view.AcquireKeyboard();
                view.Build(); ElementalSourceChooserRuntime.Outcome="elementals-chooser-open-no-spend";
            }
            catch(Exception error)
            {
                bool restored=CloseOwned("chooser-build-refused-no-spend");
                if(root!=null)Destroy(root);
                ElementalSourceChooserRuntime.RequestNativeRows(session,"chooser-build-refused:"+error.Message+";keyboardRestored="+restored);
            }
        }

        // Live Game.Keyboard.Disabled. CountingGuard.Value acquires/releases
        // one count, not a boolean assignment; nothing here Resets it or
        // writes another UI's count. Native Assembly-CSharp only reads it.
        private static ElementalKeyboardContext LiveKeyboard()
        {
            var keyboard=Game.Instance==null?null:Game.Instance.Keyboard;
            CountingGuard guard=keyboard==null?null:keyboard.Disabled;
            return guard==null?null:new ElementalKeyboardContext(keyboard,guard,()=>guard.GuardCount,
                ()=>guard.Value=true,()=>guard.Value=false);
        }

        /// <summary>Null when the chooser could take the keyboard now.</summary>
        internal static string KeyboardRefusal(){return Lease.Admit(LiveKeyboard());}

        private void AcquireKeyboard()
        {
            if(!Lease.Acquire(LiveKeyboard()))
                throw new InvalidOperationException("Native keyboard unavailable: "+Lease.Outcome);
        }

        private void Build()
        {
            var canvasRect=_session.Canvas.rootCanvas.transform as RectTransform;
            float width=Mathf.Min(1000,canvasRect.rect.width*.92f),height=Mathf.Min(820,canvasRect.rect.height*.92f);
            _panel=Box("Panel",transform,new Vector2(width,height));
            _panel.gameObject.AddComponent<Image>().color=new Color(.08f,.075f,.065f,.99f);
            Label(_panel,"Elementals",new Vector2(24,-14),new Vector2(width-48,42),30);
            Label(_panel,"Choose a rank and element, then choose which spell to cast.",new Vector2(24,-56),new Vector2(width-48,46),19);
            var rankBar=TopBox("Ranks",_panel,new Vector2(24,-108),new Vector2(width-48,48));
            int[] ranks=_session.Sources.Select(value=>value.Rank).Distinct().OrderBy(value=>value).ToArray();
            Button first=null;
            for(int i=0;i<ranks.Length;i++)
            {
                int rank=ranks[i];
                var button=Button(rankBar,ElementalSourceChooserPolicy.RankTitle(rank),
                    new Vector2(i*(width-48)/ranks.Length,0),new Vector2((width-48)/ranks.Length-6,46),()=>ChooseRank(rank));
                _rankButtons.Add(rank,button);
                if(first==null)first=button;
            }
            _species=TopBox("Elements",_panel,new Vector2(24,-168),new Vector2(width-48,76));
            var viewport=TopBox("SourcesViewport",_panel,new Vector2(24,-256),new Vector2(width-48,height-374));
            viewport.gameObject.AddComponent<Image>().color=new Color(.12f,.115f,.10f,1);
            viewport.gameObject.AddComponent<RectMask2D>();
            _sources=TopBox("Sources",viewport,Vector2.zero,new Vector2(width-48,0));
            var layout=_sources.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;
            layout.spacing=8;layout.padding=new RectOffset(8,8,8,8);
            var fit=_sources.gameObject.AddComponent<ContentSizeFitter>();fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=_sources;
            scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity=32;
            _status=Label(_panel,"Select an element.",new Vector2(24,-height+104),new Vector2(width-380,82),18);
            _cast=Button(_panel,"Cast",new Vector2(width-340,-height+82),new Vector2(144,54),Cast);
            Button(_panel,"Cancel",new Vector2(width-184,-height+82),new Vector2(144,54),()=>CloseOwned("cancelled-no-spend"));
            _cast.interactable=false;
            ChooseRank(ranks[0]);
            if(first!=null)EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void ChooseRank(int rank)
        {
            _selection.ClearSelection();
            _elementButtons.Clear();_sourceButtons.Clear();
            _rank=rank;_creature=null;Clear(_species);Clear(_sources);_cast.interactable=false;
            var keys=ElementalSourceChooserPolicy.Rank(rank).CreatureKeys;
            float width=_species.rect.width/4;
            for(int i=0;i<keys.Count;i++)
            {
                string key=keys[i]; bool present=_session.Sources.Any(value=>value.Rank==rank&&value.CreatureKey==key);
                var button=Button(_species,ElementalSourceChooserPolicy.Title(key),new Vector2(i*width,0),new Vector2(width-6,72),()=>ChooseCreature(key));
                _elementButtons.Add(key,button);
                button.interactable=present;
                var icon=_session.Sources.Where(value=>value.Rank==rank && value.CreatureKey==key)
                    .OrderBy(value=>ElementalSourceChooserPolicy.Parent(value.Source.Blueprint.AssetGuid)==null?0:1)
                    .Select(value=>value.Child.Blueprint.Icon).FirstOrDefault(value=>value!=null);
                if(icon!=null)
                {
                    var imageRect=TopBox("ElementIcon",button.transform,new Vector2(6,-8),new Vector2(54,54));
                    var image=imageRect.gameObject.AddComponent<Image>();image.sprite=icon;image.preserveAspect=true;image.raycastTarget=false;
                    InsetCaption(button.GetComponentInChildren<TextMeshProUGUI>(),66,8,5,5);
                }
            }
            _status.text="Choose an element, then a spell to cast.";
        }

        private void ChooseCreature(string key)
        {
            _selection.ClearSelection();
            _sourceButtons.Clear();
            _creature=key;Clear(_sources);
            var choices=_session.Sources.Where(value=>value.Rank==_rank&&value.CreatureKey==key).ToArray();
            foreach(var source in choices)
            {
                var button=Button(_sources,"Cast using: "+source.Label,Vector2.zero,new Vector2(_sources.rect.width-16,64),()=>ChooseSource(source));
                _sourceButtons.Add(source,button);
                var size=button.gameObject.AddComponent<LayoutElement>();size.minHeight=64;size.preferredHeight=64;
                var caption=button.GetComponentInChildren<TextMeshProUGUI>();
                size.preferredHeight=Mathf.Max(64,caption.GetPreferredValues(caption.text,_sources.rect.width-32,10000).y+12);
            }
            var info=Label(_sources,"Each spell keeps its own effects, metamagic and casting costs.",Vector2.zero,new Vector2(_sources.rect.width-16,72),18);
            var infoSize=info.gameObject.AddComponent<LayoutElement>();infoSize.minHeight=72;
            infoSize.preferredHeight=Mathf.Max(72,info.GetPreferredValues(info.text,_sources.rect.width-16,10000).y+12);
            _cast.interactable=false;_status.text=ElementalSourceChooserPolicy.Title(key)+" · Choose a spell.";
            if(choices.Length==1)ChooseSource(choices[0]);
        }

        private void ChooseSource(ElementalNativeSource source)
        {
            if(!_selection.Select(source)) {_status.text=SelectionMessage(_selection.Outcome);return;}
            _status.text=source.Label;
            var old=_sources.Find("NativeSourceRules");
            if(old!=null){old.name="RetiredSourceRules";old.gameObject.SetActive(false);Destroy(old.gameObject);}
            var text=Label(_sources,source.Cost,Vector2.zero,new Vector2(_sources.rect.width-16,240),18);
            text.name="NativeSourceRules";text.gameObject.AddComponent<LayoutElement>().preferredHeight=
                Mathf.Max(120,text.GetPreferredValues(source.Cost,_sources.rect.width-16,10000).y+16);
            string reason=ElementalSourceChooserRuntime.Validate(_session,source);
            _cast.interactable=reason==null;
            if(reason!=null)_status.text=SelectionMessage(reason);
        }

        private static string SelectionMessage(string outcome)
        {
            switch (outcome)
            {
                case "stale-presentation":
                case "stale-or-foreign-source":
                    return "That selection is out of date. Reopen Elementals to choose a spell.";
                case "choose-source": return "Choose a spell to cast.";
                default: return outcome;
            }
        }

        private void Cast()
        {
            try {if(!_selection.Cast()&&_status!=null)_status.text=SelectionMessage(_selection.Outcome);}
            catch(Exception){if(_status!=null)_status.text="The spell could not be cast. Reopen Elementals and try again.";}
        }

        // Request-owned observer drives these exact rendered Button events.
        // It does not call the selection policy/dispatch seam in their place.
        internal static void ReviewChoose(int rank,string creature,ElementalNativeSource source,bool cast)
        {
            var view=_owned;
            if(view==null || !view._session.Current)throw new InvalidOperationException("No current actual chooser view.");
            view._rankButtons[rank].onClick.Invoke();
            var element=view._elementButtons[creature];
            if(!element.interactable)throw new InvalidOperationException("Actual elemental button unavailable.");
            element.onClick.Invoke();
            if(source!=null)
            {
                var button=view._sourceButtons[source];
                if(!button.interactable)throw new InvalidOperationException("Actual source button unavailable.");
                button.onClick.Invoke();
            }
            if(cast)
            {
                if(!view._cast.interactable)throw new InvalidOperationException("Actual Cast button unavailable: "+view._status.text);
                view._cast.onClick.Invoke();
            }
        }
        internal static bool ReviewTryCast()
        {
            var view=_owned;
            if(view==null || !view._session.Current || !view._cast.interactable)return false;
            view._cast.onClick.Invoke();return true;
        }

        private void Update()
        {
            if(_closing)return;
            var session=_session;
            // Lazy, in order: once the game, session or (Unity-destroyed)
            // owner is gone, nothing later is read and the view still closes,
            // cancelling and releasing its own keyboard count. The overlay
            // lives on the root canvas, so the owner's destruction alone
            // would not remove it.
            if(!ElementalChooserGate.KeepOpen(
                ()=>Game.Instance!=null && session!=null && _selection!=null && session.Current,
                ()=>Game.Instance.IsControllerGamepad,
                ()=>ElementalSourceChooserRuntime.ModeName,
                ()=>session.Owner!=null && session.Owner.gameObject.activeInHierarchy))
            {CloseOwned("source-context-changed-no-spend");return;}
            if(Input.GetKeyDown(KeyCode.Escape)){CloseOwned("cancelled-no-spend");return;}
            if(_selection.Selected!=null)_cast.interactable=ElementalSourceChooserRuntime.Validate(_session,_selection.Selected)==null;
        }

        public void OnCancel(BaseEventData data){CloseOwned("cancelled-no-spend");}
        internal static bool CloseOwned(string reason)
        {
            var view=_owned;if(view==null||view._closing)return LastKeyboardRestored;
            return view.Close(reason,true);
        }
        private bool Close(string reason,bool destroy)
        {
            var view=this;
            view._closing=true;_owned=null;
            bool restored=false;
            try
            {
                restored=ElementalChooserGate.CloseNoSpend(view._selection,()=>{
                    if(EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject!=null&&
                        EventSystem.current.currentSelectedGameObject.transform.IsChildOf(view.transform))
                        EventSystem.current.SetSelectedGameObject(view._previousSelection!=null&&view._previousSelection.activeInHierarchy?view._previousSelection:null);
                },Lease,LiveKeyboard);
            }
            finally
            {
                ElementalSourceChooserRuntime.Outcome=reason+"; "+KeyboardOutcome;
                if(destroy)Destroy(view.gameObject);
            }
            return restored;
        }
        private void OnDestroy(){if(!_closing)Close("chooser-destroyed-no-spend",false);}

        private TextMeshProUGUI Label(Transform parent,string text,Vector2 position,Vector2 size,int fontSize)
        {
            var rect=TopBox("Label",parent,position,size);var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
            // TMP initializes a default text rectangle when attached. Apply
            // the actual layout after that initialization, not before it.
            rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=position;rect.sizeDelta=size;
            label.font=_session.Font;label.fontSize=fontSize;label.color=new Color(.91f,.86f,.72f,1);
            label.text=text;label.enableWordWrapping=true;label.raycastTarget=false;return label;
        }
        private Button Button(Transform parent,string text,Vector2 position,Vector2 size,Action action)
        {
            var rect=TopBox("Choice",parent,position,size);var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.24f,.21f,.15f,1);
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(()=>action());
            rect.gameObject.AddComponent<ElementalChooserCancel>();
            InsetCaption(Label(rect,text,new Vector2(8,-5),new Vector2(size.x-16,size.y-10),18),8,8,5,5);
            return button;
        }
        private static void InsetCaption(TextMeshProUGUI label,float left,float right,float top,float bottom)
        {
            var rect=(RectTransform)label.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=new Vector2(left,bottom);rect.offsetMax=new Vector2(-right,-top);
        }
        private static RectTransform Box(string name,Transform parent,Vector2 size)
        {var obj=new GameObject(name,typeof(RectTransform));var rect=(RectTransform)obj.transform;rect.SetParent(parent,false);rect.sizeDelta=size;return rect;}
        private static RectTransform TopBox(string name,Transform parent,Vector2 position,Vector2 size)
        {var rect=Box(name,parent,size);rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=position;return rect;}
        private static void Clear(Transform root){foreach(Transform child in root){child.gameObject.SetActive(false);Destroy(child.gameObject);}}
    }

    internal sealed class ElementalChooserCancel : MonoBehaviour,ICancelHandler
    {public void OnCancel(BaseEventData data){ElementalSourceChooserView.CloseOwned("cancelled-no-spend");}}
}
