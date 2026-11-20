using KSP.Localization;
using ClickThroughFix;
using KSP.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using Log = KSPBuildTools.Log;

namespace TUFX
{

	public class ConfigurationGUI : MonoBehaviour
	{

		private static Rect windowRect = new Rect(Screen.width - 900, 40, 805, 600);
		private int windowID = 0;
		private Vector2 scrollPos = new Vector2();
		private Vector2 editScrollPos = new Vector2();
		private Vector2 texScrollPos = new Vector2();

		/// <summary>
		/// Cached list of all profile names currently loaded at the time the GUI was created.
		/// </summary>
		private List<string> profileNames = new List<string>();

		/// <summary>
		/// Cached dictionaries of temporary variables used by the UI for user-input values.
		/// These are necessary because IMGUI is stateless; otherwise it is difficult for a user to type a number
		/// with a decimal since a roundtrip through Parse and ToString will remove it
		/// </summary>
		private Dictionary<string, string> propertyStringStorage = new Dictionary<string, string>();
		private Dictionary<string, float> propertyFloatStorage = new Dictionary<string, float>();
		private Dictionary<string, bool> effectBoolStorage = new Dictionary<string, bool>();

		/// <summary>
		/// Available textures for the curret 'select texture' assignment.
		/// </summary>
		private List<Texture2D> textures = new List<Texture2D>();
		/// <summary>
		/// Values used by texture selection mode for UI display
		/// </summary>
		private string effect, property, texture;
		/// <summary>
		/// Callback for when texture is selected...
		/// </summary>
		private Action<Texture2D> textureUpdateCallback = null;

		enum GUIMode
		{
			SelectProfile,
			EditProfile,
			SelectTexture,
			EditSpline,
		}

		private GUIMode selectionMode = 0;

		public void Awake()
		{
			windowID = GetInstanceID();
			profileNames.Clear();
			profileNames.AddRange(TexturesUnlimitedFXLoader.INSTANCE.Profiles.Keys);

			gameObject.layer = 5;
			gameObject.AddComponent<RectTransform>();

			var canvasRenderer = gameObject.AddComponent<CanvasRenderer>();
			canvasRenderer.cullTransparentMesh = true;
			var image = gameObject.AddComponent<UnityEngine.UI.Image>();
			image.color = new Color(0, 0, 0, 0);
			image.raycastTarget = true;

			gameObject.transform.SetParent(MainCanvasUtil.MainCanvas.transform, false);

			// Ensure the RectTransform is anchored to the top-left of the screen
			var rectTransform = transform as RectTransform;
			rectTransform.anchorMin = new Vector2(0, 0);
			rectTransform.anchorMax = new Vector2(0, 0);
			rectTransform.pivot = new Vector2(0, 0);
		}

		public void OnGUI()
		{
			try
			{
				if (UIMasterController.Instance.IsUIShowing)
				{
					windowRect = ClickThruBlocker.GUIWindow(windowID, windowRect, updateWindow, Localizer.Format("#TUFX_217"), HighLogic.Skin.window);

					var rectTransform = transform as RectTransform;
					rectTransform.anchoredPosition = new Vector2(windowRect.x, Screen.height - windowRect.y - windowRect.height);
					rectTransform.sizeDelta = new Vector2(windowRect.width, windowRect.height);
				}
			}
			catch (Exception e)
			{
				MonoBehaviour.print(Localizer.Format("#TUFX_52"));
				MonoBehaviour.print(e.Message);
				MonoBehaviour.print(System.Environment.StackTrace);
			}
		}

		private void AddLabelRow(string text)
		{
			GUILayout.BeginHorizontal();
			GUILayout.Label(text);
			GUILayout.EndHorizontal();
		}

		void DrawHeader()
		{
			var currentProfile = TexturesUnlimitedFXLoader.INSTANCE.CurrentProfile;
			var allProfilers = TexturesUnlimitedFXLoader.INSTANCE.Profiles;

			GUILayout.BeginHorizontal();
			GUILayout.Label(Localizer.Format("#TUFX_53"), GUILayout.Width(100));
			GUIMode selectionMode = this.selectionMode;
			if (selectionMode == GUIMode.SelectProfile)
			{
				GUILayout.Label(Localizer.Format("#TUFX_54"), GUILayout.Width(100));
				if (GUILayout.Button(Localizer.Format("#TUFX_55")))
				{
					this.selectionMode = GUIMode.EditProfile;
				}
			}
			else if (selectionMode == GUIMode.EditProfile)
			{
				GUILayout.Label(Localizer.Format("#TUFX_56"), GUILayout.Width(100));
				if (GUILayout.Button(Localizer.Format("#TUFX_57"), GUILayout.Width(200)))
				{
					this.selectionMode = GUIMode.SelectProfile;
				}
			}
			else //texture or spline edit modes
			{
				GUILayout.Label(Localizer.Format("#TUFX_58"), GUILayout.Width(100));
				if (GUILayout.Button(Localizer.Format("#TUFX_59"), GUILayout.Width(200)))
				{
					this.selectionMode = GUIMode.EditProfile;
					this.textures.Clear();
					this.effect = this.property = this.texture = string.Empty;
					textureUpdateCallback = null;
				}
			}

			// save current / reload current
			if (selectionMode <= GUIMode.EditProfile && currentProfile != null)
			{
				if (GUILayout.Button(Localizer.Format("#TUFX_60")))
				{
					currentProfile.SaveToDisk();
					ScreenMessages.PostScreenMessage("<color=orange>" + Localizer.Format("#TUFX_61") + "</color>", 5f, ScreenMessageStyle.UPPER_LEFT);
				}
				if (GUILayout.Button(Localizer.Format("#TUFX_62")))
				{
					currentProfile.ReloadFromNode();
					TexturesUnlimitedFXLoader.INSTANCE.RefreshCameras();
				}
			}

			if (selectionMode == GUIMode.SelectProfile)
			{
				if (GUILayout.Button(Localizer.Format("#TUFX_63")))
				{
					foreach (var profile in allProfilers.Values)
					{
						profile.SaveToDisk();
					}
					ScreenMessages.PostScreenMessage("<color=orange>" + Localizer.Format("#TUFX_64") + "</color>", 5f, ScreenMessageStyle.UPPER_LEFT);
				}
				if (GUILayout.Button(Localizer.Format("#TUFX_65")))
				{
					foreach (var profile in allProfilers.Values)
					{
						profile.ReloadFromNode();
					}
					TexturesUnlimitedFXLoader.INSTANCE.RefreshCameras();
				}
			}

			if (GUILayout.Button(Localizer.Format("#TUFX_66")))
			{
				TexturesUnlimitedFXLoader.INSTANCE.CloseConfigGui();
			}
			GUILayout.EndHorizontal();

		}

		private void updateWindow(int id)
		{
			DrawHeader();

			if (selectionMode == 0)
			{
				renderSelectionWindow();
			}
			else if (selectionMode == GUIMode.EditProfile)
			{
				renderConfigurationWindow();
			}
			else if (selectionMode == GUIMode.SelectTexture)
			{
				renderTextureSelectWindow();
			}
			else if (selectionMode == GUIMode.EditSpline)
			{
				renderSplineConfigurationWindow();
			}
			GUI.DragWindow();
		}

		private static string TranslateScene(TUFXScene scene)
		{
			switch (scene)
			{
				case TUFXScene.MainMenu: return Localizer.Format("#TUFX_201");
				case TUFXScene.SpaceCenter: return Localizer.Format("#TUFX_202");
				case TUFXScene.Editor: return Localizer.Format("#TUFX_203");
				case TUFXScene.Flight: return Localizer.Format("#TUFX_204");
				case TUFXScene.Map: return Localizer.Format("#TUFX_205");
				case TUFXScene.Internal: return Localizer.Format("#TUFX_206");
				case TUFXScene.TrackingStation: return Localizer.Format("#TUFX_207");
				default: return scene.ToString();
			}
		}

		private static string TranslateProfile(string profileName)
		{
			switch (profileName)
			{
				case "Default-Empty": return Localizer.Format("#TUFX_208");
				case "Default-Editor": return Localizer.Format("#TUFX_209");
				case "Default-MainMenu": return Localizer.Format("#TUFX_210");
				case "Default-KSC": return Localizer.Format("#TUFX_211");
				case "Default-Tracking": return Localizer.Format("#TUFX_212");
				case "Default-Flight": return Localizer.Format("#TUFX_213");
				case "Default-Internal": return Localizer.Format("#TUFX_214");
				case "Astronomer's Visual Pack": return Localizer.Format("#TUFX_215");
				case "Astronomer's Visual Pack - Ambient Occlusion Enabled": return Localizer.Format("#TUFX_216");
				default: return profileName;
			}
		}

		private void renderSelectionWindow()
		{
			TUFXScene scene = Utils.GetCurrentScene();
			AddLabelRow(Localizer.Format("#TUFX_67") + TranslateScene(scene));
			AddLabelRow(Localizer.Format("#TUFX_68") + TranslateProfile(TexturesUnlimitedFXLoader.INSTANCE.CurrentProfileName));
			AddLabelRow(Localizer.Format("#TUFX_69"));
			scrollPos = GUILayout.BeginScrollView(scrollPos);
			GUILayout.BeginVertical();
			int len = profileNames.Count;
			for (int i = 0; i < len; i++)
			{
				GUILayout.BeginHorizontal();
				if (GUILayout.Button(TranslateProfile(profileNames[i])))
				{
					string newProfileName = profileNames[i];
					Log.Debug("Profile Selected: " + newProfileName);
					TexturesUnlimitedFXLoader.INSTANCE.ChangeProfileForScene(newProfileName, scene);
				}
				GUILayout.EndHorizontal();
			}
			GUILayout.EndVertical();
			GUILayout.EndScrollView();
		}

		private void renderConfigurationWindow()
		{
			//if no profile is selected, disable the edit mode
			//there are cases where there can be no active profile if the default profiles were removed or edited out of the persistence data
			//should generally not occur, but just in case...
			if (TexturesUnlimitedFXLoader.INSTANCE.CurrentProfile == null)
			{
				GUILayout.BeginHorizontal();
				GUILayout.Label(Localizer.Format("#TUFX_70"));
				GUILayout.EndHorizontal();
				return;
			}
			editScrollPos = GUILayout.BeginScrollView(editScrollPos, false, true, (GUILayoutOption[])null);
			renderGeneralSettings(TexturesUnlimitedFXLoader.INSTANCE.CurrentProfile);
			renderAmbientOcclusionSettings();
			renderAutoExposureSettings();
			renderBloomSettings();
			renderChromaticAberrationSettings();
			renderColorGradingSettings();
			renderDepthOfFieldSettings();
			renderGrainSettings();
			renderLensDistortionSettings();
			renderMotionBlurSettings();
			renderScatteringSettings();
			renderVignetteSettings();
			GUILayout.EndScrollView();
		}

		private void renderTextureSelectWindow()
		{
			GUILayout.BeginVertical();
			GUILayout.Label(Localizer.Format("#TUFX_71") + effect);
			GUILayout.Label(Localizer.Format("#TUFX_72") + property);
			GUILayout.Label(Localizer.Format("#TUFX_73") + texture);
			texScrollPos = GUILayout.BeginScrollView(texScrollPos);
			int len = textures.Count;
			for (int i = 0; i < len; i++)
			{
				if (GUILayout.Button(textures[i].name, GUILayout.Width(340)))
				{
					textureUpdateCallback?.Invoke(textures[i]);
					this.texture = textures[i].name;
				}
			}
			GUILayout.FlexibleSpace();
			GUILayout.EndScrollView();
			GUILayout.EndVertical();
			GUI.DragWindow();
		}

		private void renderSplineConfigurationWindow()//TODO - spline configuration window
		{

		}

		private void initializeTextureSelectMode(string effectName, string propertyName, string currentTextureName, Action<Texture2D> onSelect)
		{
			effect = property = texture = string.Empty;
			textureUpdateCallback = null;
			textures.Clear();
			TUFXEffectTextureList list;
			if (!TexturesUnlimitedFXLoader.INSTANCE.EffectTextureLists.TryGetValue(effectName, out list))
			{
				this.selectionMode = GUIMode.EditProfile;
				return;
			}
			textures.AddRange(list.GetTextures(propertyName));
			effect = effectName;
			property = propertyName;
			texture = currentTextureName;
			textureUpdateCallback = onSelect;
		}

		#region REGION Effect Settings Rendering

		private void renderGeneralSettings(TUFXProfile profile)
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);

			if (DrawGroupHeader(Localizer.Format("#TUFX_74")))
			{
				bool hdrChanged = renderHDRSettings(profile);
				bool primaryChanged = renderAntialiasingSettings(Localizer.Format("#TUFX_75"), ref profile.Antialiasing);
				bool secondaryChanged = renderAntialiasingSettings(Localizer.Format("#TUFX_76"), ref profile.SecondaryCameraAntialiasing);

				if (hdrChanged || primaryChanged || secondaryChanged)
				{
					TexturesUnlimitedFXLoader.INSTANCE.RefreshCameras();
				}
			}
			GUILayout.EndVertical();
		}

		private bool renderHDRSettings(TUFXProfile profile)
		{
			GUILayout.BeginHorizontal();
			GUILayout.Label(Localizer.Format("#TUFX_77"), GUILayout.Width(200));
			bool enabled = profile.HDREnabled;
			string buttonText = enabled ? Localizer.Format("#TUFX_78") : Localizer.Format("#TUFX_79");
			bool changed = false;
			if (GUILayout.Button(buttonText, GUILayout.Width(100)))
			{
				profile.HDREnabled = !enabled;
				changed = true;

			}

			GUILayout.EndHorizontal();
			return changed;
		}

		private bool renderAntialiasingSettings(string label, ref AntialiasingParameters parameters)
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			bool needRefresh = false;

			if (DrawGroupHeader(label))
			{
				try
				{
					needRefresh = AddEnumField(Localizer.Format("#TUFX_80"), ref parameters.Mode);

					switch (parameters.Mode)
					{
						case PostProcessLayer.Antialiasing.SubpixelMorphologicalAntialiasing:
							AddEnumField("Quality", ref parameters.SubpixelMorphologicalAntialiasing.quality);
							break;
						case PostProcessLayer.Antialiasing.FastApproximateAntialiasing:
							AddBoolField(Localizer.Format("#TUFX_81"), ref parameters.FastApproximateAntialiasing.fastMode);
							AddBoolField(Localizer.Format("#TUFX_82"), ref parameters.FastApproximateAntialiasing.keepAlpha);
							break;
						case PostProcessLayer.Antialiasing.TemporalAntialiasing:
							AddFloatField(Localizer.Format("#TUFX_83"), ref parameters.TemporalAntialiasing.jitterSpread, 0, 1);
							AddFloatField(Localizer.Format("#TUFX_84"), ref parameters.TemporalAntialiasing.sharpness, 0, 3);
							AddFloatField(Localizer.Format("#TUFX_85"), ref parameters.TemporalAntialiasing.stationaryBlending, 0, 0.99f);
							AddFloatField(Localizer.Format("#TUFX_86"), ref parameters.TemporalAntialiasing.motionBlending, 0, 0.99f);
							break;
					}
				}
				catch (Exception ex)
				{
					Debug.LogException(ex);
				}
			}

			GUILayout.EndVertical();

			return needRefresh;
		}

		private void renderAmbientOcclusionSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_87"), out AmbientOcclusion ao))
			{
				AddEnumParameter(Localizer.Format("#TUFX_80"), ao.mode);
				AddFloatParameter(Localizer.Format("#TUFX_88"), ao.intensity, 0, 10);
				AddColorParameter(Localizer.Format("#TUFX_89"), ao.color);
				AddBoolParameter(Localizer.Format("#TUFX_90"), ao.ambientOnly);
				AddFloatParameter(Localizer.Format("#TUFX_91"), ao.noiseFilterTolerance, -8, 0);
				AddFloatParameter(Localizer.Format("#TUFX_92"), ao.blurTolerance, -8, -1);
				AddFloatParameter(Localizer.Format("#TUFX_93"), ao.upsampleTolerance, -12, -1);
				AddFloatParameter(Localizer.Format("#TUFX_94"), ao.thicknessModifier, 0, 5);
				AddFloatParameter(Localizer.Format("#TUFX_95"), ao.zBias, 0, 1);
				AddFloatParameter(Localizer.Format("#TUFX_96"), ao.directLightingStrength, 0, 1);
				AddFloatParameter(Localizer.Format("#TUFX_97"), ao.radius, 0, 1);
			}
			GUILayout.EndVertical();
		}

		private void renderAutoExposureSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_98"), out AutoExposure ae))
			{
				AddVector2Parameter(Localizer.Format("#TUFX_99"), ae.filtering);
				AddFloatParameter(Localizer.Format("#TUFX_100"), ae.minLuminance, -9, 9);
				AddFloatParameter(Localizer.Format("#TUFX_101"), ae.maxLuminance, -9, 9);
				AddFloatParameter(Localizer.Format("#TUFX_102"), ae.keyValue, 0, 10);
				AddEnumParameter(Localizer.Format("#TUFX_103"), ae.eyeAdaptation);
				AddFloatParameter(Localizer.Format("#TUFX_104"), ae.speedUp, 0, 10);
				AddFloatParameter(Localizer.Format("#TUFX_105"), ae.speedDown, 0, 10);
			}
			GUILayout.EndVertical();
		}

		private void renderBloomSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_106"), out Bloom bl))
			{
				AddFloatParameter(Localizer.Format("#TUFX_88"), bl.intensity, 0, 10);
				AddFloatParameter(Localizer.Format("#TUFX_107"), bl.threshold, 0, 2);
				AddFloatParameter(Localizer.Format("#TUFX_108"), bl.softKnee, 0, 1);
				AddFloatParameter(Localizer.Format("#TUFX_109"), bl.clamp, 0, 64000);
				AddFloatParameter(Localizer.Format("#TUFX_110"), bl.diffusion, 0, 20);
				AddFloatParameter(Localizer.Format("#TUFX_111"), bl.anamorphicRatio, -1, 1);
				AddColorParameter(Localizer.Format("#TUFX_89"), bl.color);
				AddBoolParameter(Localizer.Format("#TUFX_81"), bl.fastMode);
				AddTextureParameter(Localizer.Format("#TUFX_112"), bl.dirtTexture, BuiltinEffect.Bloom.ToString(), "DirtTexture");
				AddFloatParameter(Localizer.Format("#TUFX_114"), bl.dirtIntensity, 0, 2);
			}
			GUILayout.EndVertical();
		}

		private void renderChromaticAberrationSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_115"), out ChromaticAberration ca))
			{
				AddTextureParameter(Localizer.Format("#TUFX_116"), ca.spectralLut, BuiltinEffect.ChromaticAberration.ToString(), "SpectralLut");
				AddFloatParameter(Localizer.Format("#TUFX_88"), ca.intensity, 0, 1);
				AddBoolParameter(Localizer.Format("#TUFX_81"), ca.fastMode);
			}
			GUILayout.EndVertical();
		}

		private void renderColorGradingSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_118"), out ColorGrading cg))
			{
				AddEnumParameter(Localizer.Format("#TUFX_80"), cg.gradingMode);
				if (cg.gradingMode == GradingMode.External)
				{
					AddTextureParameter(Localizer.Format("#TUFX_119"), cg.externalLut, BuiltinEffect.ColorGrading.ToString(), "ExternalLut");
				}
				else if (cg.gradingMode == GradingMode.LowDefinitionRange)
				{
					AddTextureParameter(Localizer.Format("#TUFX_121"), cg.ldrLut, BuiltinEffect.ColorGrading.ToString(), "LdrLut");
					AddFloatParameter(Localizer.Format("#TUFX_123"), cg.ldrLutContribution, 0, 1);
				}
				else if (cg.gradingMode == GradingMode.HighDefinitionRange)
				{
					AddEnumParameter(Localizer.Format("#TUFX_124"), cg.tonemapper);
					if (cg.tonemapper == Tonemapper.Custom)
					{
						AddFloatParameter(Localizer.Format("#TUFX_125"), cg.toneCurveToeStrength, 0, 1);
						AddFloatParameter(Localizer.Format("#TUFX_126"), cg.toneCurveToeLength, 0, 1);
						AddFloatParameter(Localizer.Format("#TUFX_127"), cg.toneCurveShoulderStrength, 0, 1);
						AddFloatParameter(Localizer.Format("#TUFX_128"), cg.toneCurveShoulderLength, 0, 64000);
						AddFloatParameter(Localizer.Format("#TUFX_129"), cg.toneCurveShoulderAngle, 0, 1);
						AddFloatParameter(Localizer.Format("#TUFX_130"), cg.toneCurveGamma, 0.001f, 64000);
					}
				}
				AddFloatParameter(Localizer.Format("#TUFX_131"), cg.temperature, -100, 100);
				AddFloatParameter(Localizer.Format("#TUFX_132"), cg.tint, -100, 100);
				AddColorParameter(Localizer.Format("#TUFX_133"), cg.colorFilter);
				AddFloatParameter(Localizer.Format("#TUFX_134"), cg.hueShift, -180, 180);
				AddFloatParameter(Localizer.Format("#TUFX_135"), cg.saturation, -100, 100);
				AddFloatParameter(Localizer.Format("#TUFX_136"), cg.brightness, -100, 100);
				AddFloatParameter(Localizer.Format("#TUFX_137"), cg.postExposure, -64000, 64000);
				AddFloatParameter(Localizer.Format("#TUFX_138"), cg.contrast, -100, 100);

				AddFloatParameter(Localizer.Format("#TUFX_139"), cg.mixerRedOutRedIn, -200, 200);
				AddFloatParameter(Localizer.Format("#TUFX_140"), cg.mixerRedOutGreenIn, -200, 200);
				AddFloatParameter(Localizer.Format("#TUFX_141"), cg.mixerRedOutBlueIn, -200, 200);
				AddFloatParameter(Localizer.Format("#TUFX_142"), cg.mixerGreenOutRedIn, -200, 200);
				AddFloatParameter(Localizer.Format("#TUFX_143"), cg.mixerGreenOutGreenIn, -200, 200);
				AddFloatParameter(Localizer.Format("#TUFX_144"), cg.mixerGreenOutBlueIn, -200, 200);
				AddFloatParameter(Localizer.Format("#TUFX_145"), cg.mixerBlueOutRedIn, -200, 200);
				AddFloatParameter(Localizer.Format("#TUFX_146"), cg.mixerBlueOutGreenIn, -200, 200);
				AddFloatParameter(Localizer.Format("#TUFX_147"), cg.mixerBlueOutBlueIn, -200, 200);

				AddVector4Parameter(Localizer.Format("#TUFX_148"), cg.lift);
				AddVector4Parameter(Localizer.Format("#TUFX_149"), cg.gamma);
				AddVector4Parameter(Localizer.Format("#TUFX_150"), cg.gain);

				if (cg.gradingMode == GradingMode.LowDefinitionRange)
				{
					AddSplineParameter(Localizer.Format("#TUFX_151"), cg.masterCurve);
					AddSplineParameter(Localizer.Format("#TUFX_152"), cg.redCurve);
					AddSplineParameter(Localizer.Format("#TUFX_153"), cg.greenCurve);
					AddSplineParameter(Localizer.Format("#TUFX_154"), cg.blueCurve);
				}

				AddSplineParameter(Localizer.Format("#TUFX_155"), cg.hueVsHueCurve);
				AddSplineParameter(Localizer.Format("#TUFX_156"), cg.hueVsSatCurve);
				AddSplineParameter(Localizer.Format("#TUFX_157"), cg.satVsSatCurve);
				AddSplineParameter(Localizer.Format("#TUFX_158"), cg.lumVsSatCurve);
			}
			GUILayout.EndVertical();
		}

		private void renderDepthOfFieldSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_159"), out DepthOfField df))
			{
				AddFloatParameter(Localizer.Format("#TUFX_160"), df.focusDistance, 0.1f, 64000);
				AddFloatParameter(Localizer.Format("#TUFX_161"), df.aperture, 0.05f, 32f);
				AddFloatParameter(Localizer.Format("#TUFX_162"), df.focalLength, 1f, 300f);
				AddEnumParameter(Localizer.Format("#TUFX_163"), df.kernelSize);
				AddBoolParameter(Localizer.Format("#TUFX_164"), df.useCameraFov);
			}
			GUILayout.EndVertical();
		}

		private void renderGrainSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_165"), out Grain gr))
			{
				AddBoolParameter(Localizer.Format("#TUFX_166"), gr.colored);
				AddFloatParameter(Localizer.Format("#TUFX_88"), gr.intensity, 0, 1);
				AddFloatParameter(Localizer.Format("#TUFX_167"), gr.size, 0.3f, 3f);
				AddFloatParameter(Localizer.Format("#TUFX_168"), gr.lumContrib, 0, 1);
			}
			GUILayout.EndVertical();
		}

		private void renderLensDistortionSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_169"), out LensDistortion ld))
			{
				AddFloatParameter(Localizer.Format("#TUFX_88"), ld.intensity, -100, 100);
				AddFloatParameter(Localizer.Format("#TUFX_170"), ld.intensityX, 0, 1);
				AddFloatParameter(Localizer.Format("#TUFX_171"), ld.intensityY, 0, 1);
				AddFloatParameter(Localizer.Format("#TUFX_172"), ld.centerX, -1, 1);
				AddFloatParameter(Localizer.Format("#TUFX_173"), ld.centerY, -1, 1);
				AddFloatParameter(Localizer.Format("#TUFX_174"), ld.scale, 0.01f, 5f);
			}
			GUILayout.EndVertical();
		}

		private void renderMotionBlurSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_175"), out MotionBlur mb))
			{
				AddFloatParameter(Localizer.Format("#TUFX_176"), mb.shutterAngle, 0f, 360f);
				AddIntParameter(Localizer.Format("#TUFX_177"), mb.sampleCount, 4, 32);
			}
			GUILayout.EndVertical();
		}

		private void renderScatteringSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_178"), out TUBISEffect sc))
			{
				AddFloatParameter(Localizer.Format("#TUFX_179"), sc.Exposure, 0f, 50f);
			}
			GUILayout.EndVertical();
		}

		private void renderVignetteSettings()
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			if (AddEffectHeader(Localizer.Format("#TUFX_180"), out Vignette vg))
			{
				AddEnumParameter(Localizer.Format("#TUFX_80"), vg.mode);
				AddColorParameter(Localizer.Format("#TUFX_89"), vg.color);
				AddVector2Parameter(Localizer.Format("#TUFX_181"), vg.center);
				AddFloatParameter(Localizer.Format("#TUFX_88"), vg.intensity, 0, 1);
				AddFloatParameter(Localizer.Format("#TUFX_182"), vg.smoothness, 0.01f, 1f);
				AddFloatParameter(Localizer.Format("#TUFX_183"), vg.roundness, 0, 1);
				AddBoolParameter(Localizer.Format("#TUFX_184"), vg.rounded);
				AddTextureParameter(Localizer.Format("#TUFX_185"), vg.mask, BuiltinEffect.Vignette.ToString(), "Mask");
				AddFloatParameter(Localizer.Format("#TUFX_186"), vg.opacity, 0, 1);
			}
			GUILayout.EndVertical();
		}

		#endregion

		#region REGION - Parameter Rendering Methods

		private bool DrawGroupHeaderInternal(string label, Action DrawLabel)
		{
			GUILayout.BeginVertical(HighLogic.Skin.box);
			GUILayout.BeginHorizontal();

			if (!effectBoolStorage.TryGetValue(label, out bool showProps))
			{
				effectBoolStorage.Add(label, showProps = true);
			}

			if (GUILayout.Button(showProps ? Localizer.Format("#TUFX_187") : ">", GUILayout.Width(20)))
			{
				showProps = !showProps;
				effectBoolStorage[label] = showProps;
			}

			DrawLabel();

			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			return showProps;
		}

		private bool DrawGroupHeader(string label)
		{
			return DrawGroupHeaderInternal(label, () =>
			{
				GUILayout.Label(label);
			});
		}

		private bool DrawGroupHeader(string label, ref bool enabled)
		{
			bool overrideEnabled = enabled;
			bool showProps = DrawGroupHeaderInternal(label, () =>
			{
				overrideEnabled = GUILayout.Toggle(overrideEnabled, label);
			});

			enabled = overrideEnabled;
			return showProps && overrideEnabled;
		}

		private bool AddEffectHeader<T>(string label, out T effect) where T : PostProcessEffectSettings
		{
			effect = TexturesUnlimitedFXLoader.INSTANCE.CurrentProfile.GetSettingsFor<T>();

			bool effectEnabled = effect != null && effect.enabled;
			bool showProps = DrawGroupHeader(label, ref effectEnabled);

			if (effectEnabled && effect == null)
			{
				effect = ScriptableObject.CreateInstance<T>();
				TexturesUnlimitedFXLoader.INSTANCE.CurrentProfile.Settings.Add(effect);
				TexturesUnlimitedFXLoader.INSTANCE.RefreshCameras();
			}

			if (effect)
			{
				effect.enabled.Override(effectEnabled);
			}


			return showProps;
		}

		bool DrawParamToggle(string label, ParameterOverride param)
		{
			param.overrideState = GUILayout.Toggle(param.overrideState, label, GUILayout.Width(200), GUILayout.Height(22));
			return param.overrideState;
		}

		private void AddEnumParameter<Tenum>(string label, ParameterOverride<Tenum> param)
		{
			Tenum value = param.value;
			Type type = value.GetType();
			Tenum[] values = (Tenum[])Enum.GetValues(type);
			int index = values.IndexOf(value);

			GUILayout.BeginHorizontal();
			if (DrawParamToggle(label, param))
			{
				if (GUILayout.Button("<", GUILayout.Width(110)))
				{
					index--;
					if (index < 0) { index = values.Length - 1; }
					param.Override(values[index]);
				}
				GUILayout.Label(value.ToString(), GUILayout.Width(220));
				if (GUILayout.Button(">", GUILayout.Width(110)))
				{
					index++;
					if (index >= values.Length) { index = 0; }
					param.Override(values[index]);
				}
			}

			GUILayout.EndHorizontal();
		}

		private bool AddEnumField<Tenum>(string label, ref Tenum param) where Tenum : Enum
		{
			Tenum value = param;
			Type type = value.GetType();
			Tenum[] values = (Tenum[])Enum.GetValues(type);
			int index = values.IndexOf(value);
			GUILayout.BeginHorizontal();
			GUILayout.Label(label, GUILayout.Width(300));
			bool changed = false;
			if (GUILayout.Button("<", GUILayout.Width(110)))
			{
				index--;
				if (index < 0) { index = values.Length - 1; }
				param = (values[index]);
				changed = true;
			}
			GUILayout.Label(value.ToString(), GUILayout.Width(220));
			if (GUILayout.Button(">", GUILayout.Width(110)))
			{
				index++;
				if (index >= values.Length) { index = 0; }
				param = (values[index]);
				changed = true;
			}
			GUILayout.EndHorizontal();
			return changed;
		}

		private void AddBoolField(string label, ref bool value)
		{
			GUILayout.BeginHorizontal();
			GUILayout.Label(label, GUILayout.Width(200), GUILayout.Height(22));

			if (GUILayout.Button(value.ToString(), GUILayout.Width(110)))
			{
				value = !value;
			}
			GUILayout.EndHorizontal();
		}

		private void AddBoolParameter(string label, ParameterOverride<bool> param)
		{
			GUILayout.BeginHorizontal();

			if (DrawParamToggle(label, param))
			{
				if (GUILayout.Button(param.value.ToString(), GUILayout.Width(110)))
				{
					param.value = !param.value;
				}
			}
			GUILayout.EndHorizontal();
		}

		private void AddIntParameter(string label, ParameterOverride<int> param, int min, int max)
		{
			GUILayout.BeginHorizontal();
			if (DrawParamToggle(label, param))
			{
				string hash = param.GetHashCode().ToString();
				string textValue = string.Empty;
				if (propertyStringStorage.ContainsKey(hash))
				{
					textValue = propertyStringStorage[hash];
				}
				else
				{
					textValue = param.value.ToString();
					propertyStringStorage.Add(hash, textValue);
				}
				string newValue = GUILayout.TextArea(textValue, GUILayout.Width(110));
				if (newValue != textValue)
				{
					textValue = newValue;
					if (int.TryParse(textValue, out int v))
					{
						param.Override(v);
					}
					propertyStringStorage[hash] = textValue;
				}
				if (!propertyFloatStorage.TryGetValue(hash, out float sliderValue))
				{
					sliderValue = param.value;
					propertyFloatStorage[hash] = sliderValue;
				}
				float sliderValue2 = GUILayout.HorizontalSlider(sliderValue, min, max, GUILayout.Width(330));
				if (sliderValue2 != sliderValue)
				{
					param.Override((int)sliderValue2);
					textValue = ((int)sliderValue2).ToString();
					propertyStringStorage[hash] = textValue;
					propertyFloatStorage[hash] = sliderValue2;
				}
			}
			GUILayout.EndHorizontal();
		}

		private void AddFloatField(string label, ref float value, float min, float max)
		{
			GUILayout.BeginHorizontal();
			GUILayout.Label(label, GUILayout.Width(200), GUILayout.Height(22));

			if (propertyStringStorage.ContainsKey(label))
			{
				string oldValue = propertyStringStorage[label];
				string newValue = GUILayout.TextArea(oldValue, GUILayout.Width(110));
				if (newValue != oldValue)
				{
					propertyStringStorage[label] = newValue;
					if (float.TryParse(newValue, out float v))
					{
						value = v;
					}
				}
			}
			else
			{
				propertyStringStorage.Add(label, value.ToString());
			}

			value = GUILayout.HorizontalSlider(value, min, max, GUILayout.Width(330));

			GUILayout.EndHorizontal();
		}

		private void AddFloatParameter(string label, ParameterOverride<float> param, float min, float max)
		{
			GUILayout.BeginHorizontal();
			if (DrawParamToggle(label, param))
			{
				string hash = param.GetHashCode().ToString();
				string textValue = string.Empty;
				if (propertyStringStorage.ContainsKey(hash))
				{
					textValue = propertyStringStorage[hash];
				}
				else
				{
					textValue = param.value.ToString();
					propertyStringStorage.Add(hash, textValue);
				}
				string newValue = GUILayout.TextArea(textValue, GUILayout.Width(110));
				if (newValue != textValue)
				{
					textValue = newValue;
					if (float.TryParse(textValue, out float v))
					{
						param.Override(v);
					}
					propertyStringStorage[hash] = textValue;
				}
				float sliderValue = GUILayout.HorizontalSlider(param.value, min, max, GUILayout.Width(330));
				if (sliderValue != param.value)
				{
					param.Override(sliderValue);
					textValue = sliderValue.ToString();
					propertyStringStorage[hash] = textValue;
				}
			}
			GUILayout.EndHorizontal();
		}

		private void AddColorParameter(string label, ParameterOverride<Color> param)
		{
			GUILayout.BeginHorizontal();
			if (DrawParamToggle(label, param))
			{
				string hash = param.GetHashCode().ToString();
				AddColorInput(Localizer.Format("#TUFX_188"), hash, ref param.value.r);
				AddColorInput(Localizer.Format("#TUFX_189"), hash, ref param.value.g);
				AddColorInput(Localizer.Format("#TUFX_190"), hash, ref param.value.b);
				AddColorInput(Localizer.Format("#TUFX_191"), hash, ref param.value.a);
			}
			GUILayout.EndHorizontal();
		}

		private void AddColorInput(string name, string hash, ref float val)
		{
			string key = hash + name;
			string curTextVal = string.Empty;
			if (propertyStringStorage.ContainsKey(key))
			{
				curTextVal = propertyStringStorage[key];
			}
			else
			{
				curTextVal = val.ToString();
				propertyStringStorage.Add(key, curTextVal);
			}
			string newValue = GUILayout.TextArea(curTextVal, GUILayout.Width(110));
			if (newValue != curTextVal)
			{
				curTextVal = newValue;
				if (float.TryParse(curTextVal, out float v))
				{
					val = v;
				}
				propertyStringStorage[key] = curTextVal;
			}
		}

		private void AddVector2Parameter(string label, ParameterOverride<Vector2> param)
		{
			GUILayout.BeginHorizontal();
			if (DrawParamToggle(label, param))
			{
				string hash = param.GetHashCode().ToString();
				AddColorInput("X", hash, ref param.value.x);
				AddColorInput(Localizer.Format("#TUFX_192"), hash, ref param.value.y);
			}
			GUILayout.EndHorizontal();
		}

		private void AddVector4Parameter(string label, ParameterOverride<Vector4> param)
		{
			GUILayout.BeginHorizontal();
			if (DrawParamToggle(label, param))
			{
				string hash = param.GetHashCode().ToString();
				AddColorInput("X", hash, ref param.value.x);
				AddColorInput(Localizer.Format("#TUFX_192"), hash, ref param.value.y);
				AddColorInput(Localizer.Format("#TUFX_193"), hash, ref param.value.z);
				AddColorInput(Localizer.Format("#TUFX_194"), hash, ref param.value.w);
			}
			GUILayout.EndHorizontal();
		}

		private void AddSplineParameter(string label, ParameterOverride<Spline> param)//TODO spine parameter configuration rendering
		{
			GUILayout.BeginHorizontal();
			GUILayout.Label(Localizer.Format("#TUFX_195"));
			GUILayout.EndHorizontal();
		}

		private void AddTextureParameter(string label, ParameterOverride<Texture> param, string effect, string paramName)
		{
			GUILayout.BeginHorizontal();
			if (DrawParamToggle(label, param))
			{
				string texLabel = param.value == null ? Localizer.Format("#TUFX_196") : param.value.name;
				if (GUILayout.Button(texLabel, GUILayout.Width(440)))
				{
					this.selectionMode = GUIMode.SelectTexture;
					this.texScrollPos = new Vector2();
					Action<Texture2D> update = (a) =>
					{
						param.Override(a);
					};
					initializeTextureSelectMode(effect, paramName, texLabel, update);
				}
			}
			GUILayout.EndHorizontal();
		}

		#endregion

	}

}
