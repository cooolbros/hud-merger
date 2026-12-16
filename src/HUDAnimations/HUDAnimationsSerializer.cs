using System;
using System.Collections.Generic;
using System.Globalization;
using HUDAnimations.Models;
using HUDAnimations.Models.Animations;
using HUDAnimations.Models.Interpolators;
using VDF;
using VDF.Exceptions;
using VDF.Models;

namespace HUDAnimations;

public static class HUDAnimationsSerializer
{
	public static HUDAnimationsFile Deserialize(string str)
	{
		VDFTokeniser tokeniser = new(str);

		static HUDAnimationsFile ReadFile(VDFTokeniser tokeniser)
		{
			HUDAnimationsFile hudAnimations = [];

			while (true)
			{
				switch (tokeniser.Read())
				{
					case Text(string Event) when StringComparer.OrdinalIgnoreCase.Equals(Event, "event"):
						hudAnimations.Add(ReadEvent(tokeniser));
						break;
					case null:
						return hudAnimations;
					case var token:
						throw new VDFSyntaxException(
							token,
							["'event'"],
							tokeniser.Index,
							tokeniser.Line,
							tokeniser.Character
						);
				}
			}
		}

		static KeyValue ReadEvent(VDFTokeniser tokeniser)
		{
			string eventName = tokeniser.Read() switch
			{
				Text(string Value) => Value,
				var token => throw new VDFSyntaxException(
					token,
					["event name"],
					tokeniser.Index,
					tokeniser.Line,
					tokeniser.Character
				)
			};

			string? conditional;

			if (tokeniser.Read(true) is Conditional(string Conditional))
			{
				conditional = Conditional;
				tokeniser.Read();
			}
			else
			{
				conditional = null;
			}

			VDFToken? openingBraceToken = tokeniser.Read();
			if (openingBraceToken is not OpenBrace)
			{
				throw new VDFSyntaxException(
					openingBraceToken,
					conditional == null ? ["'{'", "conditional"] : ["'{'"],
					tokeniser.Index,
					tokeniser.Line,
					tokeniser.Character
				);
			}

			List<HUDAnimationBase> animations = [];

			while (true)
			{
				switch (tokeniser.Read())
				{
					case Text(string Command):
						animations.Add(ReadAnimation(tokeniser, Command));
						break;
					case CloseBrace:
						return new KeyValue
						{
							Key = eventName,
							Value = animations,
							Conditional = conditional
						};
					case null:
						throw new VDFSyntaxException(
						null,
						["command", "'}'"],
						tokeniser.Index,
						tokeniser.Line,
						tokeniser.Character
					);
				}
			}
		}

		static HUDAnimationBase ReadAnimation(VDFTokeniser tokeniser, string command)
		{
			string ReadString()
			{
				VDFToken? token = tokeniser.Read();
				return token is Text(string Value)
					? Value
					: throw new VDFSyntaxException(
						token,
						["value"],
						tokeniser.Index,
						tokeniser.Line,
						tokeniser.Character
					);
			}

			float ReadNumber()
			{
				string value = ReadString();

				// Support floats with multiple decimals e.g. "0.1.5"
				string result = "";

				bool seen = false;

				foreach (char c in value)
				{
					if (c == '.')
					{
						if (!seen)
						{
							result += c;
							seen = true;
						}
					}
					else
					{
						result += c;
					}
				}

				try
				{
					return float.Parse(result, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
				}
				catch (FormatException)
				{
					throw new VDFSyntaxException(
						new Text(value),
						["number"],
						tokeniser.Index,
						tokeniser.Line,
						tokeniser.Character
					);
				}
			}

			bool ReadBool()
			{
				return ReadString() switch
				{
					"1" => true,
					"0" => false,
					var str => throw new VDFSyntaxException(
						new Text(str),
						["'1'", "'0'"],
						tokeniser.Index,
						tokeniser.Line,
						tokeniser.Character
					)
				};
			}

			string? ReadConditional()
			{
				if (tokeniser.Read(true) is Conditional(string Value))
				{
					tokeniser.Read();
					return Value;
				}

				return null;
			}

			return command.ToLowerInvariant() switch
			{
				"animate" => new Animate
				{
					Element = ReadString(),
					Property = ReadString(),
					Value = ReadString(),
					Interpolator = ReadString().ToLower() switch
					{
						"accel" => new AccelInterpolator(),
						"bias" => new BiasInterpolator { Bias = ReadNumber() },
						"bounce" => new BounceInterpolator(),
						"deaccel" => new DeAccelInterpolator(),
						"flicker" => new FlickerInterpolator { Randomness = ReadNumber() },
						"gain" => new GainInterpolator { Bias = ReadNumber() },
						"linear" => new LinearInterpolator(),
						"pulse" => new PulseInterpolator { Frequency = ReadNumber() },
						"spline" => new SplineInterpolator(),
						string interpolator => throw new VDFSyntaxException(
							new Text(interpolator),
							["Accel", "Bias", "Bounce", "DeAccel", "Flicker", "Gain", "Linear", "Pulse", "Spline"],
							tokeniser.Index,
							tokeniser.Line,
							tokeniser.Character
						)
					},
					Delay = ReadNumber(),
					Duration = ReadNumber(),
					Conditional = ReadConditional()
				},
				"firecommand" => new FireCommand
				{
					Delay = ReadNumber(),
					Command = ReadString(),
					Conditional = ReadConditional()
				},
				"playsound" => new PlaySound
				{
					Delay = ReadNumber(),
					Sound = ReadString(),
					Conditional = ReadConditional()
				},
				"runevent" => new RunEvent
				{
					Event = ReadString(),
					Delay = ReadNumber(),
					Conditional = ReadConditional()
				},
				"runeventchild" => new RunEventChild
				{
					Element = ReadString(),
					Event = ReadString(),
					Delay = ReadNumber(),
					Conditional = ReadConditional()
				},
				"setfont" => new SetFont
				{
					Element = ReadString(),
					Property = ReadString(),
					Font = ReadString(),
					Delay = ReadNumber(),
					Conditional = ReadConditional()
				},
				"setinputenabled" => new SetInputEnabled
				{
					Element = ReadString(),
					Enabled = ReadBool(),
					Delay = ReadNumber(),
					Conditional = ReadConditional()
				},
				"setstring" => new SetString
				{
					Element = ReadString(),
					Property = ReadString(),
					String = ReadString(),
					Delay = ReadNumber(),
					Conditional = ReadConditional(),
				},
				"settexture" => new SetTexture
				{
					Element = ReadString(),
					Property = ReadString(),
					Texture = ReadString(),
					Delay = ReadNumber(),
					Conditional = ReadConditional(),
				},
				"setvisible" => new SetVisible
				{
					Element = ReadString(),
					Visible = ReadBool(),
					Delay = ReadNumber(),
					Conditional = ReadConditional()
				},
				"stopanimation" => new StopAnimation
				{
					Element = ReadString(),
					Property = ReadString(),
					Delay = ReadNumber(),
					Conditional = ReadConditional()
				},
				"stopevent" => new StopEvent
				{
					Event = ReadString(),
					Delay = ReadNumber(),
					Conditional = ReadConditional()
				},
				"stoppanelanimations" => new StopPanelAnimations
				{
					Element = ReadString(),
					Delay = ReadNumber(),
					Conditional = ReadConditional()
				},
				string str => throw new VDFSyntaxException(
					new Text(str),
					["Animate", "FireCommand", "PlaySound", "RunEvent", "RunEventChild", "SetFont", "SetInputEnabled", "SetString", "SetTexture", "SetVisible", "StopAnimation", "StopEvent", "StopPanelAnimations"],
					tokeniser.Index,
					tokeniser.Line,
					tokeniser.Character
				)
			};
		}

		return ReadFile(tokeniser);
	}

	public static string Serialize(HUDAnimationsFile hudAnimations)
	{
		const char tab = '\t';
		const string newLine = "\r\n";

		string str = "";

		foreach (KeyValue keyValue in hudAnimations)
		{
			str += $"event {keyValue.Key}" + (keyValue.Conditional != null ? $" {keyValue.Conditional}" : "") + newLine;
			str += $"{{" + newLine;

			switch (keyValue.Value)
			{
				case List<HUDAnimationBase> animations:
					foreach (HUDAnimationBase animation in animations)
					{
						str += $"{tab}{animation}{newLine}";
					}
					break;
				default:
					throw new NotSupportedException();
			}

			str += $"}}" + newLine;
		}

		return str;
	}
}
