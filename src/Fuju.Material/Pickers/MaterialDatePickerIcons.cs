using Fuju;

namespace Fuju.Material;

/// <summary>The date pickers' icons, copied from Google Material Symbols Outlined.</summary>
/// <remarks>
/// Copyright 2022 Google LLC; Apache-2.0. Source: pinned Material Symbols commit
/// 10ecc14790612ca8fd164e3f4ffe9c16fc50d5b7, FILL 0, wght 400, GRAD 0, opsz 24.
/// Ours: DatePicker.kt draws the Icons.Filled set (material-icons-core), which this package does not carry; these are the
/// same symbols in the outlined style the package's other icons use. The arrows are solid in both sets.
/// </remarks>
internal static class MaterialDatePickerIcons
{
    /// <summary>Official Material Symbol <c>edit</c>, Outlined, 24 px: the toggle to text input, where DatePicker.kt's DisplayModeToggleButton draws Icons.Filled.Edit.</summary>
    public static VectorPath Edit { get; } = VectorPath.FromEncoded("__@@~F^?@@@@C?@@AAAA@AAAA@C?@@@C?@@@@C__I__e@ezA?spRrpRdzAdzArpRspR~~BezE?~nGykYdjYeRrPeVpHeVrHsX?sX?_WsH_WqHqPeR_wAsxAeRsPyG_WyG_W?_W?qXxGeVxGgVdReRdjYejY_oVje\\??rxArxA??~fCs`Fvk@lm@??ezAezA??"u8, 24);

    /// <summary>Official Material Symbol <c>date_range</c>, Outlined, 24 px: the toggle back to the calendar, where DisplayModeToggleButton draws Icons.Filled.DateRange.</summary>
    public static VectorPath DateRange { get; } = VectorPath.FromEncoded("__@@~FnA?AAAAAAAAC?AAAAAAAAC?AAAAAAAAC?AA@AA@@@@@@@@@AA@AAC?@AA@@@AAC?@@AA@AAC?@AA@AA@C__O__[dZ?lQjQjQlQ?dZ?dZkQlQmQjQeZ?eZ?mQkQkQmQ?eZ?eZjQmQlQkQdZ?__G?dZ?lQjQjQlQ?dZ?dZkQlQmQjQeZ?eZ?mQkQkQmQ?eZ?eZjQmQlQkQdZ?__G?dZ?lQjQjQlQ?dZ?dZkQlQmQjQeZ?eZ?mQkQkQmQ?eZ?eZjQmQlQkQdZ?~~T__Oxs@?pd@rd@rd@pd@?xs@?~~Z?xs@sd@pd@qd@rd@ys@?__A??~~B__C??__C__O??~~B__C??__C__A?ys@?qd@sd@sd@qd@?ys@?__[?ys@rd@qd@pd@sd@xs@?~~Z~~B__[??????????~~R~~Z??__S?????????~~V__[??~~B????????~~Z??????????__C?~~B???????????????????__C"u8, 24);

    /// <summary>Official Material Symbol <c>arrow_drop_down</c>, Outlined, 24 px: the year menu button's arrow, YearPickerMenuButton's Icons.Filled.ArrowDropDown.</summary>
    public static VectorPath ArrowDropDown { get; } = VectorPath.FromEncoded("__@@~FC?@@C__W__]~~H~~H__S?"u8, 24);

    /// <summary>Official Material Symbol <c>arrow_drop_up</c>, Outlined, 24 px: the year menu button's arrow while the years are open.</summary>
    public static VectorPath ArrowDropUp { get; } = VectorPath.FromEncoded("__@@~FC?@@C__M__[__I~~H__I__I"u8, 24);

    /// <summary>Official Material Symbol <c>keyboard_arrow_left</c>, Outlined, 24 px: the previous month, MonthsNavigation's Icons.AutoMirrored.Filled.KeyboardArrowLeft.</summary>
    public static VectorPath KeyboardArrowLeft { get; } = VectorPath.FromEncoded("__@@~FF?@@@@@C__[__c@~~J~~J__K~~JsxAsxAleHkeHmeHkeH"u8, 24).WithMirroredWhenRightToLeft(true);

    /// <summary>Official Material Symbol <c>keyboard_arrow_right</c>, Outlined, 24 px: the next month, MonthsNavigation's Icons.AutoMirrored.Filled.KeyboardArrowRight.</summary>
    public static VectorPath KeyboardArrowRight { get; } = VectorPath.FromEncoded("__@@~FF?@@@@@CkeX__WjeHjeHsxArxA__K__K~~J__KrxArxA"u8, 24).WithMirroredWhenRightToLeft(true);
}
