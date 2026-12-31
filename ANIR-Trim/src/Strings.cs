using System;
using System.Collections.Generic;

namespace AnirTrim
{
    /// <summary>Arabic text for the whole program. Technical names stay as Windows writes them.</summary>
    public static class S
    {
        // window
        public const string AppTitle = "ANIR Trim - ضبط ويندوز ١٠";
        public const string Head = "ANIR Trim";
        public const string Loading = "بيقرأ الجهاز...";

        // tabs
        public const string TabCurated = "الموصى به";
        public const string TabPrograms = "البرامج المثبتة";
        public const string TabApps = "تطبيقات ويندوز";
        public const string TabServices = "الخدمات";
        public const string TabTasks = "المهام المجدولة";
        public const string TabFeatures = "مكونات ويندوز";
        public const string TabStartup = "بدء التشغيل";
        public const string TabKept = "مش بنلمسها";

        // columns
        public const string ColName = "الاسم";
        public const string ColFrom = "الجهة";
        public const string ColRisk = "الخطورة";
        public const string ColState = "الحالة";
        public const string ColWhy = "السبب";
        public const string ColArea = "المجال";
        public const string ColKeepWhy = "ليه سايبينها";

        // buttons
        public const string BtnApply = "طبّق التغييرات";
        public const string BtnApplyN = "طبّق التغييرات ({0})";
        public const string BtnUndo = "رجّع آخر عملية";
        public const string BtnRestore = "نقطة استعادة";
        public const string BtnRecommended = "اختار الموصى به";
        public const string BtnClear = "شيل العلامات";
        public const string BtnRescan = "اقرأ من جديد";
        public const string BtnSnapshots = "السنابشوتات";
        public const string BtnDiagnose = "تشخيص الجهاز";
        public const string DblClickHint = "  ·  دوس مرتين على أي صف يعلّم عليه";

        // risk words
        public const string RiskSafe = "آمن";
        public const string RiskCareful = "بحذر";
        public const string RiskLocked = "مقفول";

        // origins
        public const string OriginWindows = "ويندوز";
        public const string OriginMicrosoft = "مايكروسوفت";
        public const string OriginThird = "طرف تالت";

        // states
        public const string StateApplied = "مطبّق";
        public const string StateNotApplied = "مش مطبّق";
        public const string StateNotHere = "مش موجود";
        public const string StateOneShot = "مرة واحدة";
        public const string StateAlreadyOff = "مطفي بالفعل";
        public const string StateInstalled = "مثبّت";
        public const string StateEnabled = "شغال";
        public const string StateDisabled = "مطفي";
        public const string StateAuto = "تلقائي";
        public const string StateManual = "يدوي";
        public const string StateBoot = "مع الإقلاع";
        public const string StateNoUninstaller = "مالوش برنامج إزالة";
        public const string StateStarts = "بيفتح مع ويندوز";
        public const string StateOptionalFeature = "مكوّن اختياري";

        // details
        public const string DetailsEmpty = "اختار حاجة من القائمة";
        public const string DetailsWhat = "هي إيه";
        public const string DetailsEffect = "لو اتشالت هيحصل إيه";
        public const string DetailsUndo = "الرجوع";
        public const string UndoHint = "شيل العلامة واضغط «طبّق التغييرات» وهيترجع.";
        public const string OneWayPrefix = "اتجاه واحد: ";

        // status lines
        public const string StatusIntro = "أخضر آمن وبيترجع، برتقالي بيحتاج حذر وممكن يأثر على ميزة، أحمر مقفول: ويندوز محتاجه.";
        public const string StatusReading = "بيقرأ الجهاز. أول قراءة بتاخد كام ثانية.";
        public const string StatusReady = "جاهز. أخضر آمن، برتقالي بحذر، أحمر مقفول.";
        public const string StatusSelected = "المختار: ";
        public const string StatusPutBack = "هيترجع: ";
        public const string StatusCount = "{0} تغيير مختار.";
        public const string StatusRecommended = "تم اختيار المجموعة الموصى بها. راجعها وبعدين اضغط «طبّق التغييرات».";
        public const string StatusCleared = "كل العلامات اتشالت. اللي مطبّق هيرجع لما تضغط «طبّق التغييرات».";
        public const string StatusRestorePoint = "بيعمل نقطة استعادة...";
        public const string StatusApplying = "بيطبّق: ";
        public const string StatusReverting = "بيرجّع: ";
        public const string StatusReading2 = "بيقرأ: ";
        public const string StatusDone = "خلص.";
        public const string StatusCountItems = "{0} عنصر في {1}.";
        public const string StatusLockedNote = " مقفول: ";
        public const string StatusNotHere = ": مش موجود على الجهاز.";
        public const string StatusRPResult = "نقطة الاستعادة: ";
        public const string SubLine = "  ·  نقطة استعادة وسنابشوت قبل كل تغيير  ·  رجوع لكل حاجة مش متعلمة «اتجاه واحد»";

        // messages
        public const string MsgTitle = "ANIR Trim";
        public const string NotWin10 = "البرنامج ده لويندوز ١٠ بس.\n\nالجهاز ده بيقول: {0}\n\nمفيش أي حاجة اتغيرت.";
        public const string NotAdmin = "البرنامج محتاج صلاحيات الأدمن علشان يغيّر الخدمات والتطبيقات والمكونات.\n\nدوس كليك يمين على البرنامج واختار «Run as administrator».\n\nمفيش أي حاجة اتغيرت.";
        public const string NothingTicked = "مفيش حاجة متعلّم عليها.";
        public const string NothingToChange = "مفيش حاجة تتغير.";
        public const string OneWayStuck = "دول مطبّقين بالفعل ومش بيترجعوا أوتوماتيك:\n\n{0}{1}";
        public const string ConfirmHead = "هيتم تغيير {0} حاجة على:\n{1}\n";
        public const string ConfirmApply = "\nهيتطبّق ({0}):\n{1}";
        public const string ConfirmInv = "\nمن قوائم الجهاز ({0}):\n{1}";
        public const string ConfirmRevert = "\nهيترجع ({0}):\n{1}";
        public const string ConfirmStuck = "\nاتجاه واحد، هيفضل زي ما هو ({0}):\n{1}";
        public const string ConfirmTail = "\nهيتم عمل نقطة استعادة وسنابشوت محفوظ قبل أي حاجة.";
        public const string ConfirmTitle = "تطبيق التغييرات";
        public const string DoneHead = "خلص.  {0} تغيير اتعمل{1}.";
        public const string DoneFail = "، {0} فشل";
        public const string RPFailed = "\nنقطة الاستعادة مش اتعملت:\n{0}\nالسنابشوت محفوظ، فالرجوع شغال.";
        public const string DoneTail = "\nبعض التغييرات بتظهر بعد ما تعمل Sign out أو تعيد التشغيل.\nالسنابشوت: {0}";
        public const string More = "   ... و{0} كمان";
        public const string NoSnapshot = "مفيش سنابشوت محفوظ لسه. بيتعمل سنابشوت كل مرة تضغط «طبّق التغييرات».";
        public const string UndoConfirm = "هيتم رجوع الجهاز لحالته قبل:\n\n{0}\n\nالخدمات والمهام والمكونات وبدء التشغيل والرجستري هترجع. التطبيقات والبرامج اللي اتشالت في العملية دي مش هترجع لوحدها.";
        public const string UndoTitle = "رجوع";
        public const string UndoDone = "تم رجوع {0} إعداد{1}.\n\nاعمل Sign out وادخل تاني علشان كل حاجة تظهر.";
        public const string UndoFailPart = "، {0} مش قادر يرجع";
        public const string RPOnlyOk = "نقطة الاستعادة اتعملت.";
        public const string RPOnlyFail = "ويندوز معملش نقطة الاستعادة:\n\n{0}\n\nويندوز بيسمح بنقطة استعادة واحدة كل ٢٤ ساعة بالافتراضي، ومحتاج System Restore يكون شغال.";
        public const string RPNoSnapshot = "السنابشوت محفوظ، فالرجوع شغال.";

        // inventory reasons
        public const string WhyNothingNeeds = "مفيش حاجة محتاجاها";
        public const string WhyServiceCareful = "بيترجع، ممكن يأثر على ميزة";
        public const string WhyTelemetry = "تليمتري وتقارير";
        public const string WhyTaskCareful = "بيترجع، ممكن يأثر على برنامج";
        public const string WhyFeature = "مكوّن اختياري، محتاج إعادة تشغيل";
        public const string WhyJunkApp = "تطبيق زيادة";
        public const string WhyAppOneWay = "اتجاه واحد، بيرجع من المتجر";
        public const string WhyProgram = "اتجاه واحد، بيشغّل برنامج الإزالة بتاعه";
        public const string WhyStartup = "بيترجع";
        public const string WhyLockedService = "ويندوز محتاجها علشان يقوم";
        public const string WhyLockedTask = "جزء من التحديثات أو Defender";
        public const string WhyLockedApp = "ويندوز مش بيسمح بشيله";
        public const string WhyLockedFeature = "برامج تانية بتعتمد عليه";
        public const string WhyLockedProgram = "مالوش برنامج إزالة";
        public const string WhyLockedOther = "مقفول";

        public const string AppEffect = "التطبيق بيتشال لكل الحسابات. الملفات اللي عملها بتفضل. الرجوع من Microsoft Store.";
        public const string AppEffectKeep = "التطبيق بيتشال لكل الحسابات. لو بتستخدمه سيبه من غير علامة. الرجوع من Microsoft Store.";
        public const string SvcUndo = "الرجوع بيرجّع نوع التشغيل القديم.";
        public const string RegUndo = "الرجوع بيرجّع القيمة القديمة.";
        public const string TaskUndo = "الرجوع بيرجّع تشغيل المهمة.";
        public const string AppUndo = "مش بيترجع أوتوماتيك. التطبيق بيرجع من Microsoft Store.";
        public const string ProgramUndo = "مش بيترجع أوتوماتيك. لازم تسطّبه تاني بنفسك.";

        public static string RestoreSkip(string raw)
        {
            if (raw == null) return "";
            if (raw.IndexOf("1440", StringComparison.Ordinal) >= 0)
                return "فيه نقطة استعادة اتعملت خلال آخر ٢٤ ساعة";
            return raw;
        }

        public static string F(string template, params object[] args)
        {
            try { return string.Format(template, args); }
            catch { return template; }
        }

        public static string Origin(string origin)
        {
            if (origin == "Microsoft") return OriginMicrosoft;
            if (origin == "Third-party") return OriginThird;
            return OriginWindows;
        }
    }
}
