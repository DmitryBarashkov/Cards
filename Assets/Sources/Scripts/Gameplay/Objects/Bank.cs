using System;
using System.Collections.Generic;
using System.Linq;
using Cards.Services;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using Zenject;

namespace Cards.Gameplay
{
    public class Bank : MonoBehaviour
    {
        [SerializeField] private List<CardCell> _cells;
        [SerializeField] private float _duration = 0.15f;

        [Inject] private LevelState _state;
        [Inject] private Level _level;
        [Inject] private Field _field;
        [Inject] private CardFactory _factory;
        [Inject] private AnimationService _animationService;
        [Inject] private IAudioService _audioService;

        private List<Card> _cards = new ();

        private List<Card> _cardsToRemove = new ();
        private Sequence _mainSequence;

        private float _upScale = 1.25f;
        private float _downScale = 0.1f;

        private int _similarCount = 3;
        private int _minCleanCount = 3;

        private int _bankSize = 7;

        private Card _lastAddedCard;
        private RectTransform _rectTransform;

        public int CardsCount => _cards.Count;

        public bool IsFull => _cards.Count == _bankSize;

        public bool CanUseCleaning => _cards.Count >= _minCleanCount;

        public bool CanUseCancel => _lastAddedCard != null;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _rectTransform.sizeDelta = new Vector2(_rectTransform.sizeDelta.x, _factory.PureHeight * 1.5f);
            _animationService.AddSequence(_mainSequence);
        }

        public void AddNewCard(Card card)
        {
            _cards.Add(card);
            _lastAddedCard = card;
        }

        public void Clear()
        {
            foreach (Card card in _cards)
                Destroy(card.gameObject);

            _cards.Clear();
            ClearLastMove();
        }

        public void PartialClean()
        {
            for (int i = 0; i < _minCleanCount; i++)
                _field.MoveToClearContainer(_cards[i]);

            _cards.RemoveRange(0, _minCleanCount);

            SetCardsInCells();
        }

        public void CancelMove()
        {
            _cards.Remove(_lastAddedCard);

            if (_lastAddedCard.IsCleared)
                _field.MoveToClearContainer(_lastAddedCard);
            else
                _lastAddedCard.MoveToField();

            ClearLastMove();
        }

        public void CheckSimilarCards()
        {
            TryClearSimilarCards();

            if (this.IsFull)
                _level.ShowLoseScreen();
            else if (_field.CardsCount == 0 && _cards.Count == 0)
                _level.ShowWinScreen();
        }

        public async UniTask<Transform> GetEmptyCellTransform()
        {
            _mainSequence?.Complete();

            await SetCards();

            foreach (var cell in _cells)
            {
                if (cell.transform.childCount == 0)
                    return cell.transform;
            }

            throw new ArgumentException("Не удалось получить пустую ячейку!");
        }

        private void TryClearSimilarCards()
        {
            if (_cards.Count < _similarCount)
            {
                SetCards().Forget();
                return;
            }

            var matchGroup = _cards
                .GroupBy(card => card.Id)
                .FirstOrDefault(group => group.Count() >= _similarCount);

            if (matchGroup == null)
                return;

            _cardsToRemove = matchGroup.ToList();

            _mainSequence = DOTween.Sequence();

            foreach (Card card in _cardsToRemove)
            {
                Transform cardTransform = card.transform;

                _cards.Remove(card);

                _mainSequence.Insert(0, cardTransform.DOScale(_upScale, _duration).SetEase(Ease.OutBack));
                _mainSequence.Insert(_duration, cardTransform.DOScale(_downScale, _duration).SetEase(Ease.InQuad));
            }

            _audioService.PlaySound(SoundType.CardBlow);

            _mainSequence.OnComplete(async () =>
            {
                ClearCards();
                SetCards().Forget();

                _state.CardsCount.Value -= _similarCount;
            });
        }

        private void SetCardsInCells()
        {
            _mainSequence?.Complete();
            _mainSequence = DOTween.Sequence();

            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].transform.SetParent(_cells[i].transform);
                _mainSequence
                    .Join(_cards[i].transform.DOMove(_cells[i].transform.position, _duration)
                    .SetEase(Ease.OutQuad));
            }

            ClearLastMove();
        }

        private void ClearCards()
        {
            foreach (Card card in _cardsToRemove)
                Destroy(card.gameObject);

            _cardsToRemove.Clear();
        }

        private async UniTask SetCards()
        {
            await UniTask.Yield();

            if (_cards.Count > 0)
                SetCardsInCells();
        }

        private void ClearLastMove()
        {
            _lastAddedCard = null;
        }
    }
}