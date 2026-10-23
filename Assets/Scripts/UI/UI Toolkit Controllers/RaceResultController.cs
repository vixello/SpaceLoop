using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using Assets.Scripts.Core;

namespace Assets.Scripts.UI
{
    public class RaceResultsController : UIController
    {
        // Elementy UI
        private VisualElement _rootElement;
        private Label _mapLabel;
        private Label _posLabel;
        private Label _suffixLabel;
        private Label _headlineLabel;
        private Label _subLabel;
        private Label _bestLapLabel;
        private VisualElement _promoContainer;
        private Label _promoTitleLabel;

        // Przyciski
        private Button _btnContinue;
        private Button _btnReplay;
        private Button _btnQueueAgain;
        private Button _btnBackRoom;

        // Konfiguracja animacji Wejścia
        private const float HERO_SHOW_DELAY = 0.1f;
        private const float TABLE_SHOW_DELAY = 0.45f;
        private const float BOTTOM_SHOW_DELAY = 0.8f;

        public override void Initialize(UIDocument document)
        {
            base.Initialize(document);
            if (_root == null) return;

            _rootElement = _root.Q<VisualElement>("root");

            // Etykiety nagłówkowe i wynikowe
            _mapLabel = _root.Q<Label>("res-map");
            _posLabel = _root.Q<Label>("res-pos");
            _suffixLabel = _root.Q<Label>("res-suffix");
            _headlineLabel = _root.Q<Label>("res-headline");
            _subLabel = _root.Q<Label>("res-sub");
            _bestLapLabel = _root.Q<Label>("res-bestlap");

            // Baner awansu (Promotion / Rank Up)
            _promoContainer = _root.Q<VisualElement>("promo");
            _promoTitleLabel = _root.Q<Label>("promo-title");

            // Przyciski akcji
            _btnContinue = _root.Q<Button>("btn-continue");
            _btnReplay = _root.Q<Button>("btn-replay");
            _btnQueueAgain = _root.Q<Button>("btn-queue-again");
            _btnBackRoom = _root.Q<Button>("btn-back-room");

            // Rejestracja zdarzeń dla przycisków
            _btnContinue?.RegisterCallback<ClickEvent>(OnContinueClicked);
            _btnReplay?.RegisterCallback<ClickEvent>(OnReplayClicked);
            _btnQueueAgain?.RegisterCallback<ClickEvent>(OnQueueAgainClicked);
            _btnBackRoom?.RegisterCallback<ClickEvent>(OnBackRoomClicked);
        }

        public override void OnShow()
        {
            base.OnShow();

            // Zresetuj stan animacji na wejściu
            ResetRevealState();
        }

        /// <summary>
        /// Uruchamia sekwencję animacji ujawniania interfejsu.
        /// Powinno być wywołane z poziomu MonoBehaviour (np. przez Coroutine / Task).
        /// </summary>
        public IEnumerator PlayRevealSequenceAnimation()
        {
            ResetRevealState();

            yield return new WaitForSeconds(HERO_SHOW_DELAY);
            _rootElement?.RemoveFromClassList("res--intro");
            _rootElement?.AddToClassList("res--show-hero");

            yield return new WaitForSeconds(TABLE_SHOW_DELAY - HERO_SHOW_DELAY);
            _rootElement?.AddToClassList("res--show-table");

            yield return new WaitForSeconds(BOTTOM_SHOW_DELAY - TABLE_SHOW_DELAY);
            _rootElement?.AddToClassList("res--show-bottom");
        }

        /// <summary>
        /// Przełącza widok między trybem Ranked a Unranked.
        /// </summary>
        public void SetRankedMode(bool isRanked)
        {
            if (_rootElement == null) return;

            if (isRanked)
            {
                _rootElement.AddToClassList("res--ranked");
            }
            else
            {
                _rootElement.RemoveFromClassList("res--ranked");
            }
        }

        /// <summary>
        /// Wyświetla lub ukrywa baner z informacją o awansie (Rank Up).
        /// </summary>
        public void ShowPromotion(bool show, string rankTitle = "")
        {
            if (_promoContainer == null) return;

            if (show)
            {
                _promoContainer.RemoveFromClassList("rr-promo--hidden");
                if (_promoTitleLabel != null)
                {
                    _promoTitleLabel.text = rankTitle;
                }
            }
            else
            {
                _promoContainer.AddToClassList("rr-promo--hidden");
            }
        }

        private void ResetRevealState()
        {
            if (_rootElement == null) return;

            _rootElement.RemoveFromClassList("res--show-hero");
            _rootElement.RemoveFromClassList("res--show-table");
            _rootElement.RemoveFromClassList("res--show-bottom");
            _rootElement.AddToClassList("res--intro");
        }

        // Handlery przycisków
        private void OnContinueClicked(ClickEvent evt)
        {
            // Logika powrotu do menu głównego
        }

        private void OnReplayClicked(ClickEvent evt)
        {
            // Logika odtworzenia powtórki
        }

        private void OnQueueAgainClicked(ClickEvent evt)
        {
            // Logika ponownego dołączenia do kolejki (Ranked)
        }

        private void OnBackRoomClicked(ClickEvent evt)
        {
            // Logika powrotu do pokoju (Unranked)
        }
    }
}