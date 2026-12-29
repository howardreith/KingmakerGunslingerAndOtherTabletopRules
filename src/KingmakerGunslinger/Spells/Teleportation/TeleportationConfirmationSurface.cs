using System;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.UI;
using Kingmaker.UI._ConsoleUI.DialogMessageBox;
using UnityEngine;

namespace KingmakerGunslinger.Spells.Teleportation
{
    // Captures one existing native modal host. It never creates a separate window
    // or replaces a native event handler. Reflection only reads exact ownership.
    internal sealed class TeleportationConfirmationSurface
    {
        internal static readonly PropertyInfo ConsoleViewModel = typeof(DialogMessageBoxView).BaseType.GetProperty("ViewModel", BindingFlags.Instance | BindingFlags.NonPublic);
        internal static readonly FieldInfo ConsoleCallback = typeof(DialogMessageBoxVM).GetField("m_OnClose", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly DialogMessageBox _desktop;
        private readonly DialogMessageBoxView _console;
        private TeleportationConfirmationSurface(DialogMessageBox desktop, DialogMessageBoxView console)
        { _desktop = desktop; _console = console; }
        internal GameObject Host { get { return _desktop != null ? _desktop.gameObject : _console.gameObject; } }
        internal bool ControllerMatches { get { return Game.Instance != null && Game.Instance.IsControllerGamepad == (_console != null); } }
        internal DialogMessageBoxVM Model { get { return _console == null ? null : (DialogMessageBoxVM)ConsoleViewModel.GetValue(_console, null); } }
        internal bool Shown { get { return ControllerMatches && (_desktop != null ? _desktop.IsShown : _console != null && _console.gameObject.activeInHierarchy && Model != null); } }
        internal bool Owns(Action<DialogMessageBoxBase.BoxButton> callback)
        {
            if (!ControllerMatches) return false;
            if (_desktop != null) return ReferenceEquals(WorldMapPointSpellActionPatches.ConfirmationCallbackField.GetValue(_desktop), callback);
            var model = Model;
            return model != null && ReferenceEquals(ConsoleCallback.GetValue(model), callback);
        }
        internal void Close()
        {
            if (_desktop != null) _desktop.HandleForceClose();
            else { var model = Model; if (model != null) model.ForceHide(); }
        }
        internal static bool ConsoleContractValid { get { return ConsoleViewModel != null && ConsoleViewModel.PropertyType == typeof(DialogMessageBoxVM) &&
            ConsoleCallback != null && ConsoleCallback.FieldType == typeof(Action<DialogMessageBoxBase.BoxButton>); } }
        internal static TeleportationConfirmationSurface Available()
        {
            if (Game.Instance == null) return null;
            if (!Game.Instance.IsControllerGamepad)
                return DialogMessageBox.Instance == null || DialogMessageBox.Instance.IsShown ? null : new TeleportationConfirmationSurface(DialogMessageBox.Instance, null);
            if (!ConsoleContractValid) return null;
            var views = Resources.FindObjectsOfTypeAll<DialogMessageBoxView>().Where(value => value != null && value.gameObject.scene.IsValid() &&
                value.gameObject.scene.isLoaded && value.transform.parent != null && value.transform.parent.gameObject.activeInHierarchy).ToArray();
            if (views.Length != 1 || ConsoleViewModel.GetValue(views[0]) != null) return null;
            return new TeleportationConfirmationSurface(null, views[0]);
        }
        // Distinguishes an unrelated message box currently shown on screen from
        // the absence of a usable confirmation presenter. An occupied modal
        // blocks every magical action — including direct casts, which must never
        // click through or interfere with another dialog's callback — while a
        // merely unavailable presenter only blocks confirmed spells.
        internal static bool UnrelatedModalShown()
        {
            if (Game.Instance == null) return true;
            if (!Game.Instance.IsControllerGamepad)
                return DialogMessageBox.Instance != null && DialogMessageBox.Instance.IsShown;
            if (!ConsoleContractValid) return false;
            var views = Resources.FindObjectsOfTypeAll<DialogMessageBoxView>().Where(value => value != null && value.gameObject.scene.IsValid() &&
                value.gameObject.scene.isLoaded && value.transform.parent != null && value.transform.parent.gameObject.activeInHierarchy).ToArray();
            // A bound view model means a console message is currently presented.
            return views.Any(value => ConsoleViewModel.GetValue(value, null) != null);
        }

        private static readonly FieldInfo LoadingContext = typeof(Kingmaker.Assets.UI.Context.RootUiContext)
            .GetField("m_LoadingScreenContext", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo LoadingConfig = typeof(Kingmaker.UI._ConsoleUI.Context.LoadingScreen.LoadingScreenContext)
            .GetField("m_Config", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// The same question for rows already on screen, asked every frame. The
        /// game shows every console message in the one view that its loading
        /// screen context owns, so that view is read directly instead of
        /// searching all loaded objects. Nothing is kept between frames. When
        /// the view cannot be reached this way the full search answers. The
        /// game makes no second view, but another mod could, so the full search
        /// also runs twice a second. Opening a confirmation and casting always
        /// use the full search, so a row that is still shown spends nothing.
        /// </summary>
        internal static bool ModalCoversRows()
        {
            if (Game.Instance == null || !Game.Instance.IsControllerGamepad || !ConsoleContractValid) return UnrelatedModalShown();
            var root = Game.Instance.RootUiContext;
            object context = root == null || LoadingContext == null ? null : LoadingContext.GetValue(root);
            var config = context == null || LoadingConfig == null ? null :
                LoadingConfig.GetValue(context) as Kingmaker.Assets.UI.Config.LoadingScreen.LoadingScreenConfig;
            var view = config == null ? null : config.DialogMessageBoxView;
            if (view == null || !view.gameObject.scene.IsValid() || !view.gameObject.scene.isLoaded) return UnrelatedModalShown();
            if (view.transform.parent != null && view.transform.parent.gameObject.activeInHierarchy &&
                ConsoleViewModel.GetValue(view, null) != null) return true;
            float now = Time.unscaledTime;
            if (now < _nextSearch && _nextSearch - now <= SearchSeconds) return false;
            _nextSearch = now + SearchSeconds;
            return UnrelatedModalShown();
        }

        private const float SearchSeconds = 0.5f;
        private static float _nextSearch;
    }
}
