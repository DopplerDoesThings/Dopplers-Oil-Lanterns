using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using MonoMod.RuntimeDetour;
using UnityEngine;
using Newtonsoft.Json.Linq;

using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

// Use the below namespaces if you want to use CUCoreLib features. You can remove them if you don't need them.
using CUCoreLib.ContentReload;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using CUCoreLib.Saving;
using System.Collections.Generic;
using UnityEngine.UI;


namespace ModNamespace
{
    [BepInPlugin(ModGUID, ModName, ModVersion)]
    [BepInDependency("net.cucorelib", BepInDependency.DependencyFlags.HardDependency)] 
    public class Plugin : BaseUnityPlugin
    {
        public const string ModGUID = "com.Doppler.lanterns";
        public const string ModName = "Doppler's Expanded Lanterns";
        public const string ModVersion = "1.0.0";

        internal static new ManualLogSource Logger;
        private readonly Harmony _harmony = new(ModGUID);
        public static Plugin Instance { get; private set; } = null!;
        public void Awake()
        {
            Logger = base.Logger;
            Instance = this;

            _harmony.PatchAll();
            Logger.LogInfo($"Plugin {ModName} is loaded!");

            ContentReloadManager.EnableHotReload(ModGUID);

            DoStuff();
        }

        private void DoStuff()
        {
            Sprite oilLanternSprite = AssetLoader.LoadEmbeddedSprite("OilLantern.png");
            Sprite oilLanternSpriteAlt = AssetLoader.LoadEmbeddedSprite("OilLanternAlt.png");

            ItemRegistry.Register(
                "oillantern",
                new CustomItemInfo
                {
                    fullName = "Oil Lantern",
                    description = "A heavy, old fashioned oil lantern that burns fuel to produce light.", //+ "<color=yellow> Use to enable / disable sound. </color>",
                    category = "utility",
                    weight = 1.8f,
                    value = 20,
                    usable = false,
                    usableOnLimb = false,
                    decayMinutes = 45f,
                    destroyAtZeroCondition = false,
                    rec = new Recognition(6),
                    tags = "belttool",
                    Light = new LightProperties(),

                    //relatively safe since you can't use an item before its been created in the cosmic realm
                    /*useAction = (body, item) =>
                    {
                        LanternBehaviour lanternBehaviour = item.GetComponent<LanternBehaviour>();
                        lanternBehaviour.DisableGasHiss();
                    },*/

                }
                .AddSpawnComponent<LanternBehaviour>(),
                oilLanternSpriteAlt
                );

            RecipeRegistry.Register(new Recipe
            {
                INT = 5,
                category = Recipes.RecipeCategory.Utilities,
                isRepair = true,
                specialKnown = true,
                result = new RecipeResult { id = "oillantern" },
                items = new List<RecipeItem>
                {
                    new RecipeItem(0.0f) { specificId = "oillantern"},
                    new RecipeItem(250f) { specificId = "oil", isLiquid = true },
                }
            });

        }

        private sealed class LanternBehaviour : MonoBehaviour
        {
            private Item item;
            private SpriteRenderer spriteRenderer;
            //private AudioSource audioSource;

            private bool canHiss = true;

            Sprite oilLanternSprite = AssetLoader.LoadEmbeddedSprite("OilLantern.png");
            Sprite oilLanternSpriteAlt = AssetLoader.LoadEmbeddedSprite("OilLanternAlt.png");
            AudioClip oilLanternHiss = AssetLoader.LoadEmbeddedAudio("LanternHissLoop.mp3");

            private void Awake()
            {
                item = GetComponent<Item>();
                spriteRenderer = item.GetComponent<SpriteRenderer>();

                CUCoreUtils.playSoundAt(oilLanternHiss, volume: 15.0f, delay: 0f, pitch: 0.5f, position: (Vector2)item.transform.position);

                //audioSource = item.gameObject.AddComponent<AudioSource>();
            }

            private void Update()
            {
                //this creates the variable lighting effect of the lamp flickering
                CUCoreUtils.SetItemLight(item, new LightProperties
                {
                    //Apparently a 1.0, 1.0, 1.0 value so divide RGB by 255
                    Color = new Color(1f, 0.25f, 0f),
                    Intensity = (5f + ((Mathf.PerlinNoise1D(Time.time * 0.75f) - 0.5f) * 4.5f)) * Mathf.Clamp(item.condition, 0.25f, 1.0f),
                    PointLightOuterRadius = 37f,
                    PointLightInnerRadius = 2f,
                    PointLightOuterAngle = 360,
                    PointLightInnerAngle = 360,
                    FalloffIntensity = 0.75f,
                    AddLightItem = true,
                });

                //turns it off when its out of fuel
                if (item.condition <= 0)
                {
                    CUCoreUtils.SetItemLight(item, new LightProperties
                    {
                        //Apparently a 1.0, 1.0, 1.0 value so divide RGB by 255
                        Color = new Color(1f, 0.25f, 0f),
                        Intensity = 0f,
                        PointLightOuterRadius = 35f,
                        PointLightInnerRadius = 0.1f,
                        FalloffIntensity = 0.9f,
                        AddLightItem = true,
                    });

                    spriteRenderer.sprite = oilLanternSpriteAlt;
                    //audioSource.Stop();
                }
                else if (item.condition <= 1)
                {
                    spriteRenderer.sprite = oilLanternSprite;
                }

/*                if(!audioSource.isPlaying && canHiss)
                {
                    audioSource.clip = oilLanternHiss;
                    audioSource.loop = true;
                    audioSource.volume = 0.15f;
                    audioSource.pitch = UnityEngine.Random.Range(0f, 1f);
                    audioSource.Play();
                }*/
            }

/*            public void DisableGasHiss()
            {
                if(canHiss)
                {
                    canHiss = false;
                    audioSource.Stop();
                }
                else if(!canHiss)
                {
                    canHiss = true;
                }
            }*/
        }
    }
}
