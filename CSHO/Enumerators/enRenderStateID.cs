using System.ComponentModel;
using System;
using System.Globalization;

namespace HoArchive{
    
    public class enRenderStateIDConverter : EnumConverter{
        private Type enumType;

        public enRenderStateIDConverter(Type type) : base(type){
            enumType = type;
        }


        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            return sourceType == typeof(string);
        }

        public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
        {
            return destinationType == typeof(enRenderStateID);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            return (enRenderStateID)Enum.Parse(typeof(enRenderStateID), value as string);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            return ((enRenderStateID)value).ToString();
        }

    }

    [TypeConverter(typeof(enRenderStateIDConverter))]
    public enum enRenderStateID : ushort
    {
        // Low byte: GXSetZMode update-enable argument.
        GX_DEPTH_WRITE_ENABLE = 0,
        // Selects alpha comparison and GXSetZCompLoc behavior.
        GX_ALPHA_TEST_ENABLE = 1,
        // First argument of GXSetBlendMode; observed values 0 and 1.
        GX_BLEND_MODE = 2,
        // Index into the engine blendFactorTable, then GXSetBlendMode source argument.
        GX_BLEND_SOURCE_FACTOR_INDEX = 3,
        // Index into the engine blendFactorTable, then GXSetBlendMode destination argument.
        GX_BLEND_DESTINATION_FACTOR_INDEX = 4,
        // Passed to GXSetCullMode.
        GX_CULL_MODE = 5,
        // First comparison argument of GXSetAlphaCompare when alpha test is enabled.
        GX_ALPHA_COMPARE_FUNCTION = 6,
        // Low byte: reference argument of GXSetAlphaCompare.
        GX_ALPHA_REFERENCE = 7,
        // Low byte: GXSetZMode test-enable argument.
        GX_DEPTH_TEST_ENABLE = 8,
        // Low byte: GXSetDither argument.
        GX_DITHER_ENABLE = 9,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_10 = 10,
        UNKNOWN_11 = 11,
        UNKNOWN_12 = 12,
        UNKNOWN_13 = 13,
        // Zero resets GX scissor to the viewport; other-value behavior is not established.
        GX_SCISSOR_CONTROL = 14,
        UNKNOWN_15 = 15,
        UNKNOWN_16 = 16,
        UNKNOWN_17 = 17,
        UNKNOWN_18 = 18,
        // When nonzero, allows the GX destination-alpha branch if ID 38 is zero and ID 21 permits alpha writing.
        GX_DST_ALPHA_PATH_ENABLE = 19,
        UNKNOWN_20 = 20,
        // Bit 0 controls GXSetColorUpdate; bit 3 permits alpha updates.
        GX_COLOR_WRITE_MASK = 21,
        UNKNOWN_22 = 22,
        UNKNOWN_23 = 23,
        UNKNOWN_24 = 24,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_25 = 25,
        // Comparison argument of GXSetZMode.
        GX_DEPTH_COMPARE_FUNCTION = 26,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_27 = 27,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_28 = 28,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_29 = 29,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_30 = 30,
        UNKNOWN_31 = 31,
        UNKNOWN_32 = 32,
        UNKNOWN_33 = 33,
        UNKNOWN_34 = 34,
        UNKNOWN_35 = 35,
        UNKNOWN_36 = 36,
        UNKNOWN_37 = 37,
        // When nonzero, bypasses the GX destination-alpha branch and calls GXSetDstAlpha(0, 0).
        GX_DST_ALPHA_PATH_BYPASS = 38,
        // Value 1 disables GX alpha update in the destination-alpha branch; other values enable it.
        GX_ALPHA_UPDATE_SUPPRESS_IF_ONE = 39,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_40 = 40,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_41 = 41,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_42 = 42,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_43 = 43,
        UNKNOWN_44 = 44,
        // Present in assets but ignored by SetStateInt: startup leaves this slot disabled (-2). Original authoring intent unknown.
        WII_INACTIVE_STATE_45 = 45,
        // Converted/clamped to GXSetPointSize.
        GX_POINT_SIZE = 46,
        UNKNOWN_47 = 47,
        UNKNOWN_48 = 48,
        UNKNOWN_49 = 49,
        UNKNOWN_50 = 50,
        UNKNOWN_51 = 51,
        UNKNOWN_52 = 52,
        UNKNOWN_53 = 53,
        UNKNOWN_54 = 54,
        UNKNOWN_55 = 55,
        // Passed to GXSetZScaleOffset.
        GX_Z_SCALE_OFFSET = 56,
        UNKNOWN_57 = 57,
        UNKNOWN_58 = 58,
        UNKNOWN_59 = 59,
        UNKNOWN_60 = 60,
        UNKNOWN_61 = 61,
        UNKNOWN_62 = 62,
        UNKNOWN_63 = 63,
        UNKNOWN_64 = 64,
        UNKNOWN_65 = 65,
        UNKNOWN_66 = 66,
        UNKNOWN_67 = 67,
        UNKNOWN_68 = 68,
        UNKNOWN_69 = 69,
        UNKNOWN_70 = 70,
        UNKNOWN_71 = 71,
        UNKNOWN_72 = 72,
        UNKNOWN_73 = 73,
        UNKNOWN_74 = 74,
        UNKNOWN_75 = 75,
        UNKNOWN_76 = 76,
        UNKNOWN_77 = 77,
        UNKNOWN_78 = 78,
        UNKNOWN_79 = 79,
        UNKNOWN_80 = 80,
        UNKNOWN_81 = 81,
        UNKNOWN_82 = 82,
        UNKNOWN_83 = 83,
        UNKNOWN_84 = 84,
        UNKNOWN_85 = 85,
        UNKNOWN_86 = 86,
        UNKNOWN_87 = 87,
        UNKNOWN_88 = 88,
        UNKNOWN_89 = 89,
        UNKNOWN_90 = 90,
        // Converted/clamped to GXSetLineWidth.
        GX_LINE_WIDTH = 91,
    }
}