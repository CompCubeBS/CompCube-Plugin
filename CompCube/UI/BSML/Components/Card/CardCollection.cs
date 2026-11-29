using BeatSaberMarkupLanguage;
using CompCube_Models.Models.Map;
using CompCube.Extensions;
using CompCube.Utils;
using Reactive;
using Reactive.BeatSaber;
using Reactive.Components;
using Reactive.Components.Basic;
using Reactive.Yoga;
using SongCore;
using UnityEngine;
using AnimationCurve = Reactive.AnimationCurve;
using Background = Reactive.BeatSaber.Components.Background;

namespace CompCube.UI.BSML.Components.Card;

public class CardCollection : ReactiveComponent
{
    public Action<CCBeatmapData>? OnCardSelectionWasChanged { get; set; } = null;
    
    public List<CCBeatmapData> Data
    {
        get => _data.Value;
        set => _data.Value = value;
    }

    public bool Interactable
    {
        get => _interactable.Value == SelectionMode.Single;
        set => _interactable.Value = value ? SelectionMode.Single : SelectionMode.None;
    }

    private State<List<CCBeatmapData>> _data = null!;
    private State<SelectionMode> _interactable = null!;
    private AnimatedState<float> _marginSize = null!;
    
    private bool _isCardSelected = false;

    private List<Card> _cards = new();

    private Repeater<CCBeatmapData, Card> _repeater = null!;

    public void DeselectAll()
    {
        _repeater.SelectedItems = [];
    }
    
    protected override GameObject Construct()
    {
        _data = Remember(new List<CCBeatmapData>());
        _interactable = Remember(SelectionMode.Single);

        _marginSize = RememberAnimated(-5f, 400.ms, AnimationCurve.EaseOutCubic);

        return new Background()
        {
            Do = x => x.WithPointerEvents(onEnter: _ => _marginSize.TargetValue = 4f,
                                                    onLeave: _ =>
                                                    {
                                                        if (_isCardSelected)
                                                            return;
                                                        
                                                        _marginSize.TargetValue = -5f;
                                                    }),
            
            Sprite = BeatSaberResources.Sprites.rectangle,
            Color = Color.clear,
            
            FlexController =
            {
                AlignContent = Align.Center,
                AlignItems = Align.Center,
                JustifyContent = Justify.Center,
            },
            
            Children =
            {
                new Repeater<CCBeatmapData, Card>()
                {
                    FlexController =
                    {
                        FlexDirection = FlexDirection.Row,
                        sGap = _marginSize.Map(x => new YogaVector(Math.Max(0, x), 0))
                    },

                    sSelectionMode = _interactable.Map(x => x),
                    
                    OnSelectedItemsChanged = x =>
                    {
                        _isCardSelected = x.Count >= 1;
                        
                        _cards.Where(y => !x.Any(j => j == y.BeatmapData!)).ForEach(y => y.CardFloatHeight = 0f);
                        
                        OnCardSelectionWasChanged?.Invoke(x.FirstOrDefault());
                    },

                    sItems = _data.Map(x => x),

                    ConstructCell = context =>
                    {
                        var card = new Card()
                        {
                            FlexItem =
                            {
                                sMargin = _marginSize.Map(x => new YogaFrame(0, Math.Min(0f, x)))
                            },

                            OnSelect = card =>
                            {
                                card.CardFloatHeight = context.Selected ? 0f : -10f;
                                context.Selected = !context.Selected;
                            },
                            
                            BeatmapData = context.Item, 

                            // fuck
                            sImage = context.Map(x =>
                                TextureHelpers.LoadSpriteFromBeatmapFileLocationFresh(x.Item.GetBeatmapLevel()!)),
                            sText = context.Map(x => x.Item.MapCategory.ToString()),
                            sColor = context.Map(x => x.Item.MapCategory.GetColorFromCategory()),
                            Interactable = true,
                        };
                        
                        _cards.Add(card);
                        
                        // Plugin.Log.Info(_cards.Count.ToString());

                        return card;
                    }
                }.Bind(ref _repeater)
            }
        }.Use();
    }
}