namespace FarmSpect.Services;

public class LocalizationService
{
    public const string CookieName = "FarmSpect.Lang";
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly Dictionary<string, string> _en = new()
    {
        ["Nav_Analytics"] = "Analytics",
        ["Nav_Shop"] = "Shop",
        ["Nav_LogPrice"] = "Log Price",
        ["Nav_Admin"] = "Admin",
        ["Nav_Account"] = "Account",
        ["Nav_Login"] = "Login",
        ["Nav_Register"] = "Register",
        ["Nav_Logout"] = "Logout",
        ["Home_Welcome"] = "Welcome to FarmSpect",
        ["Home_Subtitle"] = "Real-time agricultural price analytics across Luzon.",
        ["No_Data"] = "No Data Recorded Yet.",

        // Analytics Dashboard & Filter Tabs (Function 2)
        ["Analytics_Title"] = "Regional Price Analytics",
        ["Analytics_Subtitle"] = "Compare verified farmgate prices across CAR, Region III, Region IV-A, and NCR.",
        ["Analytics_SelectCrop"] = "Select Crop",
        ["Analytics_Region"] = "Region",
        ["Analytics_City"] = "City / Municipality",
        ["Analytics_Tab_City"] = "Same City",
        ["Analytics_Tab_Region"] = "Same Region",
        ["Analytics_Tab_Compare"] = "Compare Regions",
        ["Analytics_Min"] = "Lowest (MIN)",
        ["Analytics_Avg"] = "Average (AVG)",
        ["Analytics_Max"] = "Highest (MAX)",
        ["Analytics_PerKg"] = "per kg",
        ["Analytics_LogsCount"] = "verified logs",
        ["Analytics_LogSingle"] = "verified log",
        ["Analytics_NoDataHint"] = "Try switching to another crop, region, or filter tab to explore available market data.",
        ["Analytics_VisualTitle"] = "Price Range Comparison",
        ["Analytics_VisualLegend"] = "Bar shows MIN to MAX range; dot marks AVG",
        ["Analytics_Table_CompareTitle"] = "Regional Price Comparison",
        ["Analytics_Table_CityTitle"] = "City Breakdown in",
        ["Analytics_Table_RecentTitle"] = "Recent Verified Price Logs",
        ["Analytics_Col_Region"] = "Region",
        ["Analytics_Col_City"] = "City / Municipality",
        ["Analytics_Col_Min"] = "MIN",
        ["Analytics_Col_Avg"] = "AVG",
        ["Analytics_Col_Max"] = "MAX",
        ["Analytics_Col_Logs"] = "Logs",
        ["Analytics_Col_SpreadNcr"] = "vs. NCR",
        ["Analytics_Col_Price"] = "Price / kg",
        ["Analytics_Col_Producer"] = "Producer",
        ["Analytics_Col_Logged"] = "Logged",
        ["Analytics_VerifiedBadge"] = "Verified",
        ["Analytics_Baseline"] = "Reference range",

        // Farmgate-to-NCR Spread (Function 5)
        ["Spread_Title"] = "Farmgate-to-NCR Price Spread",
        ["Spread_Subtitle"] = "Average price difference between farmgate supply and NCR market rates.",
        ["Spread_LocalAvg"] = "Farmgate AVG",
        ["Spread_NcrAvg"] = "NCR AVG",
        ["Spread_Markup"] = "NCR Markup",
        ["Spread_NoNcr"] = "NCR price benchmark is not yet recorded for this crop.",

        // On-the-Spot Offer Checker & Summary Card Export (Function 5)
        ["Offer_Title"] = "On-the-Spot Offer Checker",
        ["Offer_Subtitle"] = "Evaluate a buyer's offer against live verified rates.",
        ["Offer_InputLabel"] = "Check a Buyer's Offer (₱/kg)",
        ["Offer_Placeholder"] = "e.g. 42.00",
        ["Offer_CheckBtn"] = "Check Offer",
        ["Offer_Benchmark"] = "Benchmark",
        ["Offer_Invalid"] = "Enter a valid positive offer greater than ₱0.",
        ["Offer_NoBenchmark"] = "No verified benchmark data available for this selection.",
        ["Offer_Verdict_Below"] = "Below Market",
        ["Offer_Verdict_Fair"] = "Fair Market Rate",
        ["Offer_Verdict_Strong"] = "Strong Offer",
        ["Offer_Guidance_Below"] = "Offer is below the verified average. Consider negotiating closer to the recommended fair floor rate.",
        ["Offer_Guidance_Fair"] = "Offer aligns with current verified farmgate transactions in the selected location.",
        ["Offer_Guidance_Strong"] = "Above-average offer approaching or exceeding the current regional peak rate.",
        ["Offer_DeficitLabel"] = "Below AVG by",
        ["Offer_AboveLabel"] = "Above AVG by",
        ["Offer_FairFloorLabel"] = "Recommended Fair Floor",
        ["Offer_ExportBtn"] = "Export Price Summary Card",
        ["Offer_ExportReady"] = "Timestamped PNG card downloaded!",

        // Create Price Log 
        ["Log_CreateTitle"] = "Log Farmgate Price",
        ["Log_CreateSubtitle"] = "Record a verified crop transaction to update regional market analytics.",
        ["Log_Crop"] = "Crop",
        ["Log_PricePerKg"] = "Price per kg (₱)",
        ["Log_SubmitBtn"] = "Submit Price Log",
        ["Log_PendingWarning"] = "Your producer account is currently pending admin verification. You can log prices once approved.",
        ["Log_RejectedWarning"] = "Your producer verification was not approved. Please contact an administrator.",
        ["Log_Success"] = "Price log recorded and added to regional analytics!",
        ["Log_FlaggedWarning"] = "Your price log was saved, but flagged as an outlier for admin review.",

        // My Logs & Edit/Delete (Slice 4)
        ["Log_MyLogsTitle"] = "My Price Logs",
        ["Log_MyLogsSubtitle"] = "You can edit or delete your logs within 24 hours of submission.",
        ["Log_ViewMyLogs"] = "My Logs",
        ["Log_NoLogsYet"] = "You haven't recorded any price logs yet.",
        ["Log_EditTitle"] = "Edit Price Log",
        ["Log_SaveChanges"] = "Save Changes",
        ["Log_EditBtn"] = "Edit",
        ["Log_DeleteBtn"] = "Delete",
        ["Log_Locked"] = "Locked (>24h)",
        ["Log_Status_Active"] = "Active",
        ["Log_Status_Flagged"] = "Flagged",
        ["Log_UpdateSuccess"] = "Price log updated successfully!",
        ["Log_UpdateFlagged"] = "Price log updated, but flagged as an outlier for admin review.",
        ["Log_DeleteSuccess"] = "Price log deleted.",
        ["Log_WindowExpired"] = "This log can no longer be edited or deleted (24-hour window expired).",
        ["Log_DeleteConfirm"] = "Delete this price log? It will be removed from regional analytics.",

        // Admin Control Panel (Slice 6)
        ["Admin_Title"] = "Admin Control Panel",
        ["Admin_PendingBadge"] = "Pending",
        ["Admin_PendingSection"] = "Pending Producer Requests",
        ["Admin_NoPending"] = "No pending producer requests right now.",
        ["Admin_ViewIdBtn"] = "View Valid ID",
        ["Admin_ApproveBtn"] = "Approve",
        ["Admin_RejectBtn"] = "Reject",
        ["Admin_LogsSection"] = "Submitted Price Logs",
        ["Admin_NoLogs"] = "No active price logs found.",
        ["Admin_OutlierBadge"] = "Outlier",
        ["Admin_RemoveBtn"] = "Remove",
        ["Admin_RemoveConfirm"] = "Remove this price log from the board?",
        ["Admin_By"] = "by",
        ["Admin_ApproveSuccess"] = "Producer verified successfully.",
        ["Admin_RejectSuccess"] = "Producer request rejected.",
        ["Admin_RemoveSuccess"] = "Price log removed.",

        // Identity Account Manage
        ["Manage_Header"] = "Manage your account",
        ["Manage_Subheader"] = "Change your account settings",
        ["Manage_Nav_Profile"] = "Profile",
        ["Manage_Nav_Email"] = "Email",
        ["Manage_Nav_Password"] = "Password",
        ["Manage_Nav_TwoFactor"] = "Two-factor authentication",
        ["Manage_Nav_PersonalData"] = "Personal data",
        ["Manage_Username"] = "Username",
        ["Manage_PhoneNumber"] = "Phone number",
        ["Manage_SaveBtn"] = "Save"
    };

    private static readonly Dictionary<string, string> _tl = new()
    {
        ["Nav_Analytics"] = "Pagsusuri",
        ["Nav_Shop"] = "Tindahan",
        ["Nav_LogPrice"] = "Magtala ng Presyo",
        ["Nav_Admin"] = "Admin",
        ["Nav_Account"] = "Account",
        ["Nav_Login"] = "Mag-login",
        ["Nav_Register"] = "Magrehistro",
        ["Nav_Logout"] = "Mag-logout",
        ["Home_Welcome"] = "Maligayang pagdating sa FarmSpect",
        ["Home_Subtitle"] = "Real-time na pagsusuri ng presyo ng ani sa Luzon.",
        ["No_Data"] = "Wala Pang Naitalang Datos.",

        // Analytics Dashboard & Filter Tabs (Function 2)
        ["Analytics_Title"] = "Pagsusuri ng Presyo sa Rehiyon",
        ["Analytics_Subtitle"] = "Ikumpara ang beripikadong presyo ng ani sa CAR, Region III, Region IV-A, at NCR.",
        ["Analytics_SelectCrop"] = "Pumili ng Pananim",
        ["Analytics_Region"] = "Rehiyon",
        ["Analytics_City"] = "Lungsod / Munisipalidad",
        ["Analytics_Tab_City"] = "Parehong Lungsod",
        ["Analytics_Tab_Region"] = "Parehong Rehiyon",
        ["Analytics_Tab_Compare"] = "Ikumpara ang Rehiyon",
        ["Analytics_Min"] = "Pinakamababa (MIN)",
        ["Analytics_Avg"] = "Katamtaman (AVG)",
        ["Analytics_Max"] = "Pinakamataas (MAX)",
        ["Analytics_PerKg"] = "bawat kilo",
        ["Analytics_LogsCount"] = "beripikadong tala",
        ["Analytics_LogSingle"] = "beripikadong tala",
        ["Analytics_NoDataHint"] = "Subukang pumili ng ibang pananim, rehiyon, o filter tab upang makita ang mga naitalang presyo.",
        ["Analytics_VisualTitle"] = "Paghahambing ng Saklaw ng Presyo",
        ["Analytics_VisualLegend"] = "Ipinapakita ng bar ang MIN hanggang MAX; ang tuldok ang AVG",
        ["Analytics_Table_CompareTitle"] = "Paghahambing ng Presyo bawat Rehiyon",
        ["Analytics_Table_CityTitle"] = "Presyo bawat Lungsod sa",
        ["Analytics_Table_RecentTitle"] = "Mga Kamakailang Beripikadong Tala",
        ["Analytics_Col_Region"] = "Rehiyon",
        ["Analytics_Col_City"] = "Lungsod / Bayan",
        ["Analytics_Col_Min"] = "MIN",
        ["Analytics_Col_Avg"] = "AVG",
        ["Analytics_Col_Max"] = "MAX",
        ["Analytics_Col_Logs"] = "Tala",
        ["Analytics_Col_SpreadNcr"] = "laban sa NCR",
        ["Analytics_Col_Price"] = "Presyo / kg",
        ["Analytics_Col_Producer"] = "Magsasaka",
        ["Analytics_Col_Logged"] = "Naitala",
        ["Analytics_VerifiedBadge"] = "Beripikado",
        ["Analytics_Baseline"] = "Batayang saklaw",

        // Farmgate-to-NCR Spread (Function 5)
        ["Spread_Title"] = "Agwat ng Presyo: Bukid patungong NCR",
        ["Spread_Subtitle"] = "Karaniwang diperensya ng presyo sa pinagmulan at sa pamilihan ng NCR.",
        ["Spread_LocalAvg"] = "Farmgate AVG",
        ["Spread_NcrAvg"] = "NCR AVG",
        ["Spread_Markup"] = "Dagdag sa NCR",
        ["Spread_NoNcr"] = "Wala pang naitalang presyo sa NCR para sa pananim na ito.",

        // On-the-Spot Offer Checker & Summary Card Export (Function 5)
        ["Offer_Title"] = "Suriin ang Alok ng Mamimili",
        ["Offer_Subtitle"] = "Ihambing agad ang alok na presyo sa mga beripikadong tala.",
        ["Offer_InputLabel"] = "Suriin ang Alok ng Mamimili (₱/kg)",
        ["Offer_Placeholder"] = "hal. 42.00",
        ["Offer_CheckBtn"] = "Suriin",
        ["Offer_Benchmark"] = "Batayan",
        ["Offer_Invalid"] = "Maglagay ng positibong presyo na higit sa ₱0.",
        ["Offer_NoBenchmark"] = "Walang sapat na beripikadong datos para sa napiling lugar.",
        ["Offer_Verdict_Below"] = "Mababa sa Merkado",
        ["Offer_Verdict_Fair"] = "Patas na Presyo",
        ["Offer_Verdict_Strong"] = "Magandang Alok",
        ["Offer_Guidance_Below"] = "Mas mababa ang alok sa karaniwang presyo. Makipagtawaran malapit sa inirerekomendang patas na presyo.",
        ["Offer_Guidance_Fair"] = "Tumutugma ang alok sa mga kasalukuyang beripikadong bentahan sa napiling lugar.",
        ["Offer_Guidance_Strong"] = "Mataas na alok na lumalampas sa karaniwan at papalapit sa pinakamataas na presyo sa rehiyon.",
        ["Offer_DeficitLabel"] = "Mas mababa sa AVG nang",
        ["Offer_AboveLabel"] = "Mas mataas sa AVG nang",
        ["Offer_FairFloorLabel"] = "Inirerekomendang Patas na Presyo",
        ["Offer_ExportBtn"] = "I-download ang Price Summary Card",
        ["Offer_ExportReady"] = "Na-download na ang timestamped PNG card!",

        // Create Price Log 
        ["Log_CreateTitle"] = "Magtala ng Presyo ng Ani",
        ["Log_CreateSubtitle"] = "Magtala ng beripikadong presyo upang ma-update ang pagsusuri sa rehiyon.",
        ["Log_Crop"] = "Pananim",
        ["Log_PricePerKg"] = "Presyo bawat kilo (₱)",
        ["Log_SubmitBtn"] = "Isumite ang Tala",
        ["Log_PendingWarning"] = "Kasalukuyang nakabinbin ang beripikasyon ng iyong account. Maaari kang magtala kapag naaprubahan na ng admin.",
        ["Log_RejectedWarning"] = "Hindi naaprubahan ang iyong beripikasyon. Makipag-ugnayan sa administrator.",
        ["Log_Success"] = "Naitala na ang presyo at naidagdag sa pagsusuri ng rehiyon!",
        ["Log_FlaggedWarning"] = "Nai-save ang iyong tala ngunit minarkahan bilang outlier para suriin ng admin.",

        // My Logs & Edit/Delete (Slice 4)
        ["Log_MyLogsTitle"] = "Mga Tala Ko ng Presyo",
        ["Log_MyLogsSubtitle"] = "Maaari mong i-edit o burahin ang iyong tala sa loob ng 24 oras.",
        ["Log_ViewMyLogs"] = "Mga Tala Ko",
        ["Log_NoLogsYet"] = "Wala ka pang naitalang presyo.",
        ["Log_EditTitle"] = "I-edit ang Tala ng Presyo",
        ["Log_SaveChanges"] = "I-save ang Pagbabago",
        ["Log_EditBtn"] = "I-edit",
        ["Log_DeleteBtn"] = "Burahin",
        ["Log_Locked"] = "Naka-lock (>24h)",
        ["Log_Status_Active"] = "Aktibo",
        ["Log_Status_Flagged"] = "Minarkahan",
        ["Log_UpdateSuccess"] = "Matagumpay na na-update ang tala ng presyo!",
        ["Log_UpdateFlagged"] = "Na-update ang tala ngunit minarkahan bilang outlier para suriin ng admin.",
        ["Log_DeleteSuccess"] = "Nabura na ang tala ng presyo.",
        ["Log_WindowExpired"] = "Hindi na maaaring i-edit o burahin ang talang ito (lampas na sa 24 oras).",
        ["Log_DeleteConfirm"] = "Burahin ang talang ito? Aalisin ito sa pagsusuri ng rehiyon.",

        // Admin Control Panel (Slice 6)
        ["Admin_Title"] = "Panel ng Admin",
        ["Admin_PendingBadge"] = "Nakabinbin",
        ["Admin_PendingSection"] = "Mga Nakabinbing Kahilingan ng Magsasaka",
        ["Admin_NoPending"] = "Walang nakabinbing kahilingan sa ngayon.",
        ["Admin_ViewIdBtn"] = "Tingnan ang Valid ID",
        ["Admin_ApproveBtn"] = "Aprubahan",
        ["Admin_RejectBtn"] = "Tanggihan",
        ["Admin_LogsSection"] = "Mga Naisumiteng Tala ng Presyo",
        ["Admin_NoLogs"] = "Walang aktibong tala ng presyo.",
        ["Admin_OutlierBadge"] = "Outlier",
        ["Admin_RemoveBtn"] = "Alisin",
        ["Admin_RemoveConfirm"] = "Alisin ang talang ito sa price board?",
        ["Admin_By"] = "ni",
        ["Admin_ApproveSuccess"] = "Matagumpay na na-beripika ang magsasaka.",
        ["Admin_RejectSuccess"] = "Tinanggihan ang kahilingan ng magsasaka.",
        ["Admin_RemoveSuccess"] = "Naalis na ang tala ng presyo.",

        // Identity Account Manage (Slice 7)
        ["Manage_Header"] = "Pamahalaan ang iyong account",
        ["Manage_Subheader"] = "Baguhin ang mga setting ng iyong account",
        ["Manage_Nav_Profile"] = "Profile",
        ["Manage_Nav_Email"] = "Email",
        ["Manage_Nav_Password"] = "Password",
        ["Manage_Nav_TwoFactor"] = "Dalawang-hakbang na beripikasyon",
        ["Manage_Nav_PersonalData"] = "Personal na datos",
        ["Manage_Username"] = "Username",
        ["Manage_PhoneNumber"] = "Numero ng telepono",
        ["Manage_SaveBtn"] = "I-save"
    };

    public LocalizationService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string CurrentLang =>
        _httpContextAccessor.HttpContext?.Request.Cookies[CookieName] == "tl" ? "tl" : "en";

    public bool IsTagalog => CurrentLang == "tl";

    // Looks up Tagalog if active; falls back to English if missing (PDF Function 4)
    public string T(string key)
    {
        if (IsTagalog && _tl.TryGetValue(key, out var tlValue) && !string.IsNullOrWhiteSpace(tlValue))
        {
            return tlValue;
        }
        return _en.TryGetValue(key, out var enValue) ? enValue : key;
    }
}
