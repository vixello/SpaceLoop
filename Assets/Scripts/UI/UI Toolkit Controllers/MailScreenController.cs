using System.Collections.Generic;
using UnityEngine.UIElements;
using Assets.Scripts.Core;

namespace Assets.Scripts.UI
{
    public class MailScreenController : UIController
    {
        // UI Elements
        private ScrollView _mailListScrollView;
        private VisualElement _selectionBar;
        private Label _selectedCountLabel;
        private Button _btnSelectAll;
        private Button _btnDeselectAll;
        private Button _btnMarkRead;
        private VisualElement _deleteModeRow;
        private Button _btnDeleteSelected;

        // State tracking
        private bool _isSelecting = false;
        private readonly Dictionary<Button, bool> _mailSelectionStates = new Dictionary<Button, bool>();
        private readonly List<Button> _mailRows = new List<Button>();

        public override void Initialize(UIDocument document)
        {
            base.Initialize(document);
            if (_root == null) return;

            // Query elements from UXML
            _mailListScrollView = _root.Q<ScrollView>("mail-list");
            _selectionBar = _root.Q<VisualElement>("selection-bar");
            _selectedCountLabel = _root.Q<Label>("selected-count");
            _btnSelectAll = _root.Q<Button>("btn-select-all");
            _btnDeselectAll = _root.Q<Button>("btn-deselect-all");
            _btnMarkRead = _root.Q<Button>("btn-mark-read");
            _deleteModeRow = _root.Q<VisualElement>("delete-mode-row");
            _btnDeleteSelected = _root.Q<Button>("btn-delete-selected");

            // Register selection & action button callbacks
            _btnSelectAll?.RegisterCallback<ClickEvent>(evt => SelectAllMails(true));
            _btnDeselectAll?.RegisterCallback<ClickEvent>(evt => SelectAllMails(false));
            _btnMarkRead?.RegisterCallback<ClickEvent>(evt => MarkSelectedAsRead());
            _btnDeleteSelected?.RegisterCallback<ClickEvent>(evt => DeleteSelectedMails());

            // Collect mail rows and bind click behavior
            if (_mailListScrollView != null)
            {
                _mailRows.Clear();
                var rows = _mailListScrollView.Query<Button>(className: "mrow").ToList();
                foreach (var row in rows)
                {
                    _mailRows.Add(row);
                    _mailSelectionStates[row] = false;

                    row.RegisterCallback<ClickEvent>(evt => OnMailRowClicked(row));
                }
            }

            // Initially ensure selection UI is hidden / reset
            SetSelectionMode(false);
        }

        public override void OnShow()
        {
            base.OnShow();
            // Reset selection state when screen opens
            SetSelectionMode(false);
            DeselectAll();
        }

        private void SetSelectionMode(bool active)
        {
            _isSelecting = active;

            if (_mailListScrollView != null)
            {
                if (active)
                    _mailListScrollView.AddToClassList("mail-list--selecting");
                else
                    _mailListScrollView.RemoveFromClassList("mail-list--selecting");
            }

            if (_selectionBar != null)
            {
                if (active)
                    _selectionBar.RemoveFromClassList("mlist__selection-bar--hidden");
                else
                    _selectionBar.AddToClassList("mlist__selection-bar--hidden");
            }

            if (_deleteModeRow != null)
            {
                if (active)
                    _deleteModeRow.RemoveFromClassList("minbox__foot-row--hidden");
                else
                    _deleteModeRow.AddToClassList("minbox__foot-row--hidden");
            }
        }

        private void OnMailRowClicked(Button row)
        {
            // If we are in checkbox/selection mode, clicking toggles the row checkbox selection
            if (_isSelecting)
            {
                bool currentState = _mailSelectionStates.ContainsKey(row) && _mailSelectionStates[row];
                SetRowSelected(row, !currentState);
                UpdateSelectionCountUI();
            }
            else
            {
                // Normal mode: select/highlight row and open reader view
                foreach (var r in _mailRows)
                {
                    r.RemoveFromClassList("mrow--on");
                }
                row.AddToClassList("mrow--on");

                // Optional: mark individual read when opened
                row.RemoveFromClassList("mrow--unread");
            }
        }

        private void SetRowSelected(Button row, bool selected)
        {
            _mailSelectionStates[row] = selected;
            if (selected)
            {
                row.AddToClassList("mrow--selected");
            }
            else
            {
                row.RemoveFromClassList("mrow--selected");
            }
        }

        private void SelectAllMails(bool select)
        {
            if (!_isSelecting)
                SetSelectionMode(true);

            foreach (var row in _mailRows)
            {
                SetRowSelected(row, select);
            }
            UpdateSelectionCountUI();
        }

        private void DeselectAll()
        {
            foreach (var row in _mailRows)
            {
                SetRowSelected(row, false);
            }
            UpdateSelectionCountUI();
        }

        private void UpdateSelectionCountUI()
        {
            int count = 0;
            foreach (var kvp in _mailSelectionStates)
            {
                if (kvp.Value) count++;
            }

            if (_selectedCountLabel != null)
            {
                _selectedCountLabel.text = $"{count} SELECTED";
            }

            if (_btnDeleteSelected != null)
            {
                var label = _btnDeleteSelected.Q<Label>();
                if (label != null)
                {
                    label.text = $"DELETE SELECTED ({count})";
                }
            }
        }

        private void MarkSelectedAsRead()
        {
            foreach (var row in _mailRows)
            {
                if (_mailSelectionStates.ContainsKey(row) && _mailSelectionStates[row])
                {
                    row.RemoveFromClassList("mrow--unread");
                }
            }
        }

        private void DeleteSelectedMails()
        {
            // Implement deletion logic for selected mail rows here
            List<Button> toDelete = new List<Button>();
            foreach (var kvp in _mailSelectionStates)
            {
                if (kvp.Value) toDelete.Add(kvp.Key);
            }

            foreach (var row in toDelete)
            {
                _mailRows.Remove(row);
                _mailSelectionStates.Remove(row);
                row.RemoveFromHierarchy();
            }

            SetSelectionMode(false);
            DeselectAll();
        }
    }
}