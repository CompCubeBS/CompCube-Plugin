using CompCube_Models.Models.Map;
using CompCube.Extensions;
using CompCube.UI.BSML.Match;
using CompCube.Utils;
using Reactive;
using Reactive.BeatSaber;
using Reactive.BeatSaber.Components;
using Reactive.Components;
using Reactive.Yoga;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;
using Align = Reactive.Yoga.Align;
using AnimationCurve = Reactive.AnimationCurve;
using Background = Reactive.BeatSaber.Components.Background;
using FlexDirection = Reactive.Yoga.FlexDirection;
using Image = Reactive.BeatSaber.Components.Image;
using Justify = Reactive.Yoga.Justify;
using Label = Reactive.Components.Basic.Label;

namespace CompCube.UI.BSML.Components.Card;

public class Card : ReactiveComponent
{
    private const float ScaleModifier = 2.5f;

    public CCBeatmapData? BeatmapData
    {
        get => _beatmapData.Value;
        set => _beatmapData.Value = value;
    }

    private State<CCBeatmapData?> _beatmapData = null!;

    public Color Color
    {
        get => _color.Value;
        set => _color.Value = value;
    }

    public bool Interactable
    {
        get => _interactable.Value;
        set => _interactable.Value = value;
    }

    public string Text
    {
        get => _text.Value;
        set => _text.Value = value;
    }

    public Action<Card>? OnEnter { get; set; } = null;
    public Action<Card>? OnExit { get; set; } = null;
    public Action<Card>? OnSelect { get; set; } = null;

    public MapPickingViewController.State State
    {
        get => _state.Value;
        set => _state.Value = value;
    }

    public bool IsSelected
    {
        get => _isSelected.Value;
        set => _isSelected.Value = value;
    }

    public Color CardHoverColor { get; set; } = Color.white;

    private State<string> _text = null!;
    private State<Sprite> _image = null!;
    private State<Color> _color = null!;
    private State<bool> _interactable = null!;

    private AnimatedState<float> _cardFloatAnimationState = null!;

    private State<MapPickingViewController.State> _state = null!;

    private State<bool> _isSelected = null!;

    public Action<CCBeatmapData?>? OnDiscardButtonPressedCallback { get; set; } = null;
    public Action<CCBeatmapData?>? OnPlayButtonPressedCallback { get; set; } = null;

    private State<Color> _cardOutlineColor = null!;
        
    protected override GameObject Construct()
    {
        _image = Remember(null as Sprite);
        _color = Remember(Color.red);
        _interactable = Remember(true);
        _text = Remember("special");
        _cardOutlineColor = Remember(Color.white);
        _beatmapData = Remember(null as CCBeatmapData);
        _state = Remember(MapPickingViewController.State.Discard);
        _cardFloatAnimationState = RememberAnimated(0f, 250.ms, AnimationCurve.EaseOutBack);
        _isSelected = Remember(false);
        
        var isHovered = Remember(false);

        var isHoveredOrSelected = RememberDerived(_isSelected, isHovered, (selected, hovered) => selected || hovered);
        isHoveredOrSelected.AddCallback(x =>
        {
            var onNotHoveredOutlineColor =
                BeatmapData is not null ? BeatmapData.MapCategory.GetColorFromCategory() : Color.red;

            _cardOutlineColor.Value = x ? _cardOutlineColor : onNotHoveredOutlineColor;
        });

        _beatmapData.AddCallback(x => PopulateFromBeatmapCover(x));

        isHoveredOrSelected.AddCallback(x => _cardFloatAnimationState.TargetValue = x ? Math.Min(-5, _cardFloatAnimationState.TargetValue) : 0f);

        _isSelected.AddCallback(x => _cardFloatAnimationState.TargetValue = x ? -10f : 0f);
        
        var shouldShowDiscardButton = RememberDerived(_isSelected, _state, (selected, state) => selected && state is MapPickingViewController.State.Discard);

        var shouldShowPlayButton = RememberDerived(_isSelected, _state, (selected, state) => selected && state is MapPickingViewController.State.OtherPlayerPick or MapPickingViewController.State.Pick);

        return new Layout()
        {
            FlexController =
            {
                JustifyContent = Justify.Center,
                
                FlexDirection = FlexDirection.Column,
            },
            
            ContentTransform =
            {
                slocalPosition = _cardFloatAnimationState.Map(x =>
                {
                    // all working code is good code
                    try
                    {
                        var position = ContentTransform.localPosition;

                        return new Vector3(position.x, position.y, x);
                    }
                    catch
                    {
                        return Vector3.zero;
                    }
                })
            },
            
            Children =
            {
                new BsTextButton()
                { 
                    Text = "Discard!",
                    sEnabled = shouldShowDiscardButton.Map(x => x),
                                    
                    OnClick = () => OnDiscardButtonPressedCallback?.Invoke(BeatmapData)
                },
                
                new BsPrimaryTextButton()
                {
                    sInteractable = _state.Map(x => x is MapPickingViewController.State.Pick),
                    sEnabled = shouldShowPlayButton.Map(x => x),
                    Text = "Play!",
                    FlexItem =
                    {
                        Size = new YogaVector(12.5f, 7),
                    },
                            
                    OnClick = () => OnPlayButtonPressedCallback?.Invoke(BeatmapData)
                },
                
                
                new Background()
                {
                    FlexController =
                    {
                        ConstrainHorizontal = true,
                        ConstrainVertical = true,

                        AlignContent = Align.Center,
                        AlignItems = Align.Center,
                        JustifyContent = Justify.Center
                    },

                    FlexItem =
                    {
                        Size = new YogaVector(5 * ScaleModifier, 7 * ScaleModifier),
                        MaxSize = new YogaVector(5 * ScaleModifier, 7 * ScaleModifier)
                    },

                    Sprite = BeatSaberResources.Sprites.background,

                    PixelsPerUnit = 10,

                    sColor = _cardOutlineColor.Map(x => x with { a = 1f }),

                    Do = x => x.WithPointerEvents(onEnter: _ =>
                        {
                            isHovered.Value = true;
                            OnEnter?.Invoke(this);
                        },
                        onLeave: _ =>
                        {
                            isHovered.Value = false;
                            OnExit?.Invoke(this);
                        },
                        onDown: _ =>
                        {
                            OnSelect?.Invoke(this);
                        }),

                    Children =
                    {
                        new Background()
                        {
                            FlexController =
                            {
                                ConstrainHorizontal = true,
                                ConstrainVertical = true,

                                AlignContent = Align.Center,
                                AlignItems = Align.Center,
                                JustifyContent = Justify.Center,

                                FlexDirection = FlexDirection.Column,

                                Gap = 2
                            },

                            FlexItem =
                            {
                                Size = new YogaVector(5 * ScaleModifier, 7 * ScaleModifier),
                                MaxSize = new YogaVector(4.7f * ScaleModifier, 6.7f * ScaleModifier),
                            },

                            PixelsPerUnit = 10,

                            Sprite = BeatSaberResources.Sprites.background,

                            Color = new Color32(20, 20, 20, 255),

                            Children =
                            {
                                new Image()
                                {
                                    sSprite = _image.Map(x =>
                                    {
                                        if (x is null)
                                        {
                                            var texture =
                                                TextureHelpers.GetTextureFromResource(
                                                    "CompCube.Resources.compcube.png");

                                            return Sprite.Create(texture as Texture2D,
                                                new Rect(0, 0, texture.width, texture.height), Vector2.zero);
                                        }

                                        return x;
                                    }),

                                    PreserveAspect = true,

                                    Material = Resources.FindObjectsOfTypeAll<Material>()
                                        .FirstOrDefault(m => m.name == "UINoGlowRoundEdge"),

                                    FlexItem =
                                    {
                                        MaxSize = new YogaVector(4 * ScaleModifier, 4 * ScaleModifier)
                                    }
                                },

                                new Background()
                                {
                                    FlexItem =
                                    {
                                        Size = new YogaVector(3.75f * ScaleModifier, 1 * ScaleModifier),
                                    },

                                    PixelsPerUnit = 30,
                                    Sprite = BeatSaberResources.Sprites.background,

                                    sColor = _color.Map(x => x with { a = .6f }),

                                    Children =
                                    {
                                        new Label()
                                        {
                                            sText = _text.Map(x => x.ToUpperInvariant()),
                                            Color = Color.white,
                                            FontStyle = FontStyles.Italic,
                                            FontSize = 2.75f,
                                            Alignment = TextAlignmentOptions.Midline
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }.Use();
    }

    private async Task PopulateFromBeatmapCover(CCBeatmapData? beatmapData)
    {
        if (beatmapData is null)
        {
            var texture = TextureHelpers.GetTextureFromResource(
                    "CompCube.Resources.compcube.png");
            
            _image.Value = Sprite.Create(texture as Texture2D,
                new Rect(0, 0, texture.width, texture.height), Vector2.zero);
            return;
        }

        var cover = await beatmapData.GetBeatmapLevel()!.previewMediaData.GetCoverSpriteAsync();
        _image.Value = cover;
    }
}