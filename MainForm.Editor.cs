using ArdisCVDCore.modules_hw;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace ArdisCVDCore
{
    public partial class MainForm
    {
        private const string EditorCaption = "Recipe Editor";
        private const int EditorAlarmMax = 100;
        private const int EditorReflectedMax = 2000;
        private const double EditorMwMinKw = PLC210MicrowaveClient.MinSetpointKw;
        private const int EditorDirectPidMax = 5000;
        private const int EditorNameCheckMs = 300;
        private const int EditorUndoLimit = 100;

        private static readonly Font EditorValueFont = new Font("Microsoft Sans Serif", 12F, FontStyle.Regular, GraphicsUnit.Point, 204);
        private static readonly Font EditorLimitFont = new Font("Microsoft Sans Serif", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 204);
        private static readonly Font EditorCaptionFont = new Font("Microsoft Sans Serif", 7.8F, FontStyle.Regular, GraphicsUnit.Point, 204);
        private static readonly Font EditorButtonFont = new Font("Microsoft Sans Serif", 9F, FontStyle.Regular, GraphicsUnit.Point, 204);
        private static readonly Font EditorSwitchFont = new Font("Microsoft Sans Serif", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 204);
        private static readonly Font EditorNameFont = new Font("Microsoft Sans Serif", 11.25F, FontStyle.Bold, GraphicsUnit.Point, 204);
        private static readonly Font EditorListFont = new Font("Microsoft Sans Serif", 9.75F, FontStyle.Regular, GraphicsUnit.Point, 204);
        private static readonly Font EditorArrowFont = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 204);

        private static readonly int[] EditorGasTop = { 19, 88, 161, 233, 304, 378 };
        private static readonly bool EditorGasHeadersPerRow = true;
        private static readonly int[] EditorGasDecimals = { 0, 0, 0, 2, 2, 2 };
        private static readonly string[] EditorTempNames = { "Sample", "Stage H2O", "Chamber H2O", "Internal H2O", "External H2O" };
        private static readonly int[] EditorInputNumbers = { 1, 2, 5, 6, 9, 10, 3, 4 };
        private static readonly string[] EditorInputNames =
        {
            "Stage Flow < 1 lpm", "Chamber Flow < 1 lpm", "Internal Flow < 5 lpm", "External Flow < 5 lpm",
            "Water Pressure Sensor", "Chamber Open", "MW Head Flow", "MW Power Flow"
        };
        private static readonly string[] EditorReactions = { "Alarm", "Abort MW" };
        private const int EditorTempMax = 6000;

        private bool _editorMode;
        private bool _editorParked;
        private string _gasSectionTitle = "";
        private bool _editorLoading;
        private List<StepItemData> _editorSteps = new List<StepItemData>();
        private StepItemData _editorStep;
        private int _editorIndex = -1;
        private List<StepItemData> _editorClipboard = new List<StepItemData>();
        private bool _editorSelecting;
        private bool _editorMenuAtEnd;
        private string _editorPath = "";
        private string _editorSavedXml = "";
        private Timer _editorNameTimer;
        private readonly List<KeyValuePair<string, int>> _editorUndo = new List<KeyValuePair<string, int>>();
        private readonly List<KeyValuePair<string, int>> _editorRedo = new List<KeyValuePair<string, int>>();
        private string _editorUndoBase = "";
        private int _editorUndoBaseIndex = -1;
        private bool _editorUndoPending;
        private int _editorUndoChangeIndex = -1;

        private int _editorDragIndex = -1;
        private Rectangle _editorDragBox = Rectangle.Empty;
        private int _editorDropSlot = -1;

        private ToolStripMenuItem _recipeEditorMenu;
        private ToolStripMenuItem _editorCloseButton;
        private ToolStripMenuItem _editorUndoButton;
        private ToolStripMenuItem _editorRedoButton;
        private ToolStripSeparator[] _editorUndoSeparators;
        private readonly List<ToolStripItem> _editorFileItems = new List<ToolStripItem>();
        private readonly Dictionary<ToolStripItem, bool> _editorHiddenItems = new Dictionary<ToolStripItem, bool>();
        private readonly Dictionary<Control, bool> _editorHiddenControls = new Dictionary<Control, bool>();
        private readonly List<Control> _editorViews = new List<Control>();
        private readonly List<Control> _editorSeparators = new List<Control>();
        private Control[] _editorHideList;

        private NumericUpDown[] _edGasInit;
        private NumericUpDown[] _edGasEnd;
        private NumericUpDown[] _edGasAlarm;
        private NumericUpDown[] _edGasAbort;
        private CheckBox[] _edGasAlarmOn;
        private CheckBox[] _edGasAbortOn;

        private NumericUpDown _edChamberInit;
        private NumericUpDown _edChamberEnd;
        private NumericUpDown _edChamberAlarm;
        private NumericUpDown _edChamberAbort;
        private CheckBox _edChamberAlarmOn;
        private CheckBox _edChamberAbortOn;

        private CheckBox _edDirectOn;
        private NumericUpDown _edDirect;

        private NumericUpDown[] _edTempSet;
        private NumericUpDown[] _edTempAlarm;
        private NumericUpDown[] _edTempAbort;
        private CheckBox[] _edTempAlarmOn;
        private CheckBox[] _edTempAbortOn;
        private CheckBox[] _edInputOn;
        private ComboBox[] _edInputReaction;
        private Button _edTempTab;
        private Button _edInputTab;
        private Panel _edTempPage;
        private Panel _edInputPage;

        private NumericUpDown _edMwInit;
        private NumericUpDown _edMwEnd;
        private NumericUpDown _edReflAlarm;
        private NumericUpDown _edReflAbort;
        private CheckBox _edReflAlarmOn;
        private CheckBox _edReflAbortOn;
        private Button _edMicrowave;
        private Button _edWater;
        private Button _edForeVac;
        private Button _edTurbo;

        private GroupBox _edStepsGroup;
        private ListBox _edStepList;
        private GroupBox _edStepGroup;
        private TextBox _edStepName;
        private Button _edInsertBefore;
        private Button _edInsertAfter;
        private Button _edMoveUp;
        private Button _edMoveDown;
        private Button _edCopy;
        private Button _edPaste;
        private CheckBox _edCopyOnInsert;
        private Button _edDelete;

        private ContextMenuStrip _edStepMenu;
        private ToolStripMenuItem _edMenuDuplicate;
        private ToolStripMenuItem _edMenuCopy;
        private ToolStripMenuItem _edMenuPasteAfter;
        private ToolStripMenuItem _edMenuPasteValues;
        private ToolStripMenuItem _edMenuTop;
        private ToolStripMenuItem _edMenuBottom;
        private ToolStripMenuItem _edMenuDelete;

        private GroupBox _edRecipeGroup;
        private Label _edRecipeName;
        private Button _edNew;
        private Button _edOpen;
        private Button _edSave;
        private Button _edSaveAs;

        private GroupBox _edTimingGroup;
        private TimeSpinner _edHours;
        private TimeSpinner _edMinutes;
        private TimeSpinner _edSeconds;
        private CheckBox _edPause;
        private Label _edTotal;
        private TextBox _edComment;

        private void BuildRecipeEditorView(Point origin)
        {
            BuildEditorGasRows();
            BuildEditorVacuum();
            BuildEditorMicrowave();
            BuildEditorSteps(origin);
            BuildEditorRecipe(origin);

            _editorHideList = new Control[]
            {
                groupBox1, richTextBox1, richTextBox5, StatusLabel, label3, CDAPressureTextBox, label18, pictureBox30, pictureBox40,
                label1, HiVacPressure, HiVacPressureMbar, TurboSpeedBar,
                TurboSpeedCaption, TurboSpeedValue, TurboTempCaption, TurboTempValue,
                MicrowaveIncident_groupBox, StartMW, MWReconnect, PreheatBar, CloseAllValves
            };

            foreach (Control view in _editorViews)
                view.Visible = false;

            Theme.Changed += (s, e) =>
            {
                PaintEditorSeparators();
                PaintEditorTabs();
                if (_editorMode)
                    ShowEditorOutputs();
            };
        }

        private void BuildEditorGasRows()
        {
            GroupBox[] normal = { H2_groupBox, CH4_groupBox, N2_groupBox, O2_groupBox, Ar_groupBox, H22_groupBox };
            int count = normal.Length;
            _edGasInit = new NumericUpDown[count];
            _edGasEnd = new NumericUpDown[count];
            _edGasAlarm = new NumericUpDown[count];
            _edGasAbort = new NumericUpDown[count];
            _edGasAlarmOn = new CheckBox[count];
            _edGasAbortOn = new CheckBox[count];

            const int left = 46;
            int shift = EditorGasHeadersPerRow ? 11 : 0;
            for (int i = 0; i < count; i++)
            {
                GroupBox row = EditorGroup(Gas_groupBox, new Rectangle(left, EditorGasTop[i] - shift, 279, 50 + shift), normal[i].Text);
                row.Font = normal[i].Font;

                if (EditorGasHeadersPerRow)
                {
                    EditorLabel(row, new Rectangle(6, 12, 58, 14), "Init", EditorCaptionFont, ContentAlignment.MiddleCenter);
                    EditorLabel(row, new Rectangle(76, 12, 58, 14), "End", EditorCaptionFont, ContentAlignment.MiddleCenter);
                    EditorLabel(row, new Rectangle(155, 12, 60, 14), "Alarm %", EditorCaptionFont, ContentAlignment.MiddleCenter);
                    EditorLabel(row, new Rectangle(221, 12, 56, 14), "Abort %", EditorCaptionFont, ContentAlignment.MiddleCenter);
                }

                decimal max = (decimal)PLC210GasFlowClient.FullScaleSccm[i];
                decimal step = EditorGasDecimals[i] == 0 ? 1m : 0.01m;
                _edGasInit[i] = EditorSpinner(row, new Rectangle(6, 15 + shift, 58, 26), EditorValueFont, max, EditorGasDecimals[i], step);
                EditorArrow(row, new Rectangle(64, 15 + shift, 12, 26));
                _edGasEnd[i] = EditorSpinner(row, new Rectangle(76, 15 + shift, 58, 26), EditorValueFont, max, EditorGasDecimals[i], step);
                EditorSeparator(row, new Rectangle(140, 13 + shift, 1, 30));
                _edGasAlarmOn[i] = EditorCheck(row, new Rectangle(145, 21 + shift, 15, 15), "");
                _edGasAlarm[i] = EditorSpinner(row, new Rectangle(161, 17 + shift, 44, 22), EditorLimitFont, EditorAlarmMax, 0, 1);
                _edGasAbortOn[i] = EditorCheck(row, new Rectangle(213, 21 + shift, 15, 15), "");
                _edGasAbort[i] = EditorSpinner(row, new Rectangle(229, 17 + shift, 44, 22), EditorLimitFont, EditorAlarmMax, 0, 1);
            }

            if (!EditorGasHeadersPerRow)
            {
                EditorHeader(Gas_groupBox, left + 6, 58, "Init");
                EditorHeader(Gas_groupBox, left + 76, 58, "End");
                EditorHeader(Gas_groupBox, left + 161, 44, "Alarm %");
                EditorHeader(Gas_groupBox, left + 229, 44, "Abort %");
            }

            BuildEditorStepAlarms(left);
        }

        private void ClipEditorPipes()
        {
            if (_scaler == null || _edGasInit == null)
                return;

            int limit = Gas_groupBox.Left + _edGasInit[0].Parent.Left;
            foreach (PictureBox pipe in new[] { pictureBox79, pictureBox19, pictureBox15, pictureBox80, pictureBox11 })
            {
                Rectangle bounds = _scaler.ScaledBounds(pipe);
                if (_editorMode && bounds.Left < limit && bounds.Right > limit)
                    bounds.Width = limit - bounds.Left;
                if (pipe.Bounds != bounds)
                    pipe.Bounds = bounds;
            }
        }

        private void BuildEditorStepAlarms(int left)
        {
            GroupBox box = EditorGroup(Gas_groupBox, new Rectangle(left, 432, 279, 180), "Step Alarms");
            _edTempTab = EditorButton(box, new Rectangle(6, 16, 132, 22), "Temperature", (s, e) => ShowEditorAlarmPage(true));
            _edInputTab = EditorButton(box, new Rectangle(141, 16, 132, 22), "Inputs", (s, e) => ShowEditorAlarmPage(false));

            _edTempPage = new Panel { Bounds = new Rectangle(3, 40, 273, 136) };
            _edInputPage = new Panel { Bounds = new Rectangle(3, 40, 273, 136), Visible = false };
            box.Controls.Add(_edTempPage);
            box.Controls.Add(_edInputPage);

            EditorLabel(_edTempPage, new Rectangle(75, 0, 50, 13), "Set, °C", EditorCaptionFont, ContentAlignment.MiddleCenter);
            EditorLabel(_edTempPage, new Rectangle(131, 0, 60, 13), "Alarm %", EditorCaptionFont, ContentAlignment.MiddleCenter);
            EditorLabel(_edTempPage, new Rectangle(197, 0, 60, 13), "Abort %", EditorCaptionFont, ContentAlignment.MiddleCenter);

            int rows = EditorTempNames.Length;
            _edTempSet = new NumericUpDown[rows];
            _edTempAlarm = new NumericUpDown[rows];
            _edTempAbort = new NumericUpDown[rows];
            _edTempAlarmOn = new CheckBox[rows];
            _edTempAbortOn = new CheckBox[rows];
            for (int i = 0; i < rows; i++)
            {
                int y = 14 + 23 * i;
                EditorLabel(_edTempPage, new Rectangle(3, y, 72, 22), EditorTempNames[i], EditorCaptionFont, ContentAlignment.MiddleLeft);
                _edTempSet[i] = EditorSpinner(_edTempPage, new Rectangle(75, y, 50, 22), EditorLimitFont, EditorTempMax, 0, 1);
                _edTempAlarmOn[i] = EditorCheck(_edTempPage, new Rectangle(131, y + 4, 15, 15), "");
                _edTempAlarm[i] = EditorSpinner(_edTempPage, new Rectangle(147, y, 44, 22), EditorLimitFont, EditorAlarmMax, 0, 1);
                if (i == 0)
                    continue;
                _edTempAbortOn[i] = EditorCheck(_edTempPage, new Rectangle(197, y + 4, 15, 15), "");
                _edTempAbort[i] = EditorSpinner(_edTempPage, new Rectangle(213, y, 44, 22), EditorLimitFont, EditorAlarmMax, 0, 1);
            }

            _edInputOn = new CheckBox[EditorInputNumbers.Length];
            _edInputReaction = new ComboBox[EditorInputNumbers.Length];
            for (int i = 0; i < 6; i++)
            {
                int y = 2 + 22 * i;
                _edInputOn[i] = EditorCheck(_edInputPage, new Rectangle(3, y, 165, 21), EditorInputNames[i]);
                _edInputReaction[i] = EditorCombo(_edInputPage, new Rectangle(170, y, 100, 21));
            }
        }

        private ComboBox EditorCombo(Control parent, Rectangle bounds)
        {
            ComboBox combo = new ComboBox
            {
                Bounds = bounds,
                Font = EditorCaptionFont,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            combo.Items.AddRange(EditorReactions);
            combo.SelectedIndex = 0;
            combo.SelectedIndexChanged += EditorValue_Changed;
            parent.Controls.Add(combo);
            return combo;
        }

        private void ShowEditorAlarmPage(bool temperature)
        {
            _edTempPage.Visible = temperature;
            _edInputPage.Visible = !temperature;
            PaintEditorTabs();
        }

        private void PaintEditorTabs()
        {
            foreach (Button tab in new[] { _edTempTab, _edInputTab })
            {
                bool on = tab == _edTempTab ? _edTempPage.Visible : _edInputPage.Visible;
                tab.BackColor = on ? Theme.Current.Accent : Theme.Current.ButtonBack;
                tab.ForeColor = on ? Theme.Current.AccentText : Theme.Current.Text;
            }
        }

        private void BuildEditorVacuum()
        {
            GroupBox chamber = EditorGroup(Vacuum_groupBox, new Rectangle(17, 141, 192, 110), groupBox3.Text);
            chamber.Font = groupBox3.Font;
            _edChamberInit = EditorSpinner(chamber, new Rectangle(6, 16, 80, 26), EditorValueFont, MaxRecipeChamberTorr, 1, 0.1m);
            EditorArrow(chamber, new Rectangle(86, 16, 20, 26));
            _edChamberEnd = EditorSpinner(chamber, new Rectangle(106, 16, 80, 26), EditorValueFont, MaxRecipeChamberTorr, 1, 0.1m);
            _edChamberAlarmOn = EditorCheck(chamber, new Rectangle(6, 50, 44, 18), "Alarm");
            _edChamberAlarm = EditorSpinner(chamber, new Rectangle(50, 48, 44, 22), EditorLimitFont, EditorAlarmMax, 0, 1);
            _edChamberAbortOn = EditorCheck(chamber, new Rectangle(98, 50, 44, 18), "Abort");
            _edChamberAbort = EditorSpinner(chamber, new Rectangle(142, 48, 44, 22), EditorLimitFont, EditorAlarmMax, 0, 1);
            _edDirectOn = EditorCheck(chamber, new Rectangle(6, 82, 116, 18), "PID Direct Output");
            _edDirect = EditorSpinner(chamber, new Rectangle(124, 80, 62, 22), EditorLimitFont, EditorDirectPidMax, 0, 5);

            _edTurbo = EditorPumpButton(Vacuum_groupBox, TurboVacPump, (s, e) => ToggleEditorOutput(step => step.HiVacPump.Enable = !step.HiVacPump.Enable));
            _edForeVac = EditorPumpButton(Vacuum_groupBox, ForeVacPump, (s, e) => ToggleEditorOutput(step => step.ForeVacPump.Enable = !step.ForeVacPump.Enable));
        }

        private void BuildEditorMicrowave()
        {
            GroupBox power = EditorGroup(Microwave_groupBox, new Rectangle(8, 16, 178, 64), "Microwave Power (kW)");
            power.Font = MicrowaveIncident_groupBox.Font;
            EditorLabel(power, new Rectangle(8, 13, 74, 14), "Init", EditorCaptionFont, ContentAlignment.MiddleCenter);
            EditorLabel(power, new Rectangle(96, 13, 74, 14), "End", EditorCaptionFont, ContentAlignment.MiddleCenter);
            decimal maxKw = (decimal)PLC210MicrowaveClient.MaxSetpointKw;
            _edMwInit = EditorSpinner(power, new Rectangle(8, 29, 74, 26), EditorValueFont, maxKw, 2, 0.1m);
            EditorArrow(power, new Rectangle(82, 29, 14, 26));
            _edMwEnd = EditorSpinner(power, new Rectangle(96, 29, 74, 26), EditorValueFont, maxKw, 2, 0.1m);
            _edMwInit.Minimum = (decimal)EditorMwMinKw;
            _edMwEnd.Minimum = (decimal)EditorMwMinKw;

            GroupBox reflected = EditorGroup(Microwave_groupBox, new Rectangle(194, 16, 179, 64), "Reflected Power (W)");
            reflected.Font = MicrowaveIncident_groupBox.Font;
            _edReflAlarm = EditorSpinner(reflected, new Rectangle(8, 29, 74, 26), EditorValueFont, EditorReflectedMax, 0, 1);
            _edReflAbort = EditorSpinner(reflected, new Rectangle(96, 29, 74, 26), EditorValueFont, EditorReflectedMax, 0, 1);
            _edReflAlarmOn = EditorCheck(reflected, new Rectangle(8, 12, 74, 16), "Alarm");
            _edReflAbortOn = EditorCheck(reflected, new Rectangle(96, 12, 74, 16), "Abort");
            CenterCheckOver(_edReflAlarmOn, _edReflAlarm);
            CenterCheckOver(_edReflAbortOn, _edReflAbort);

            _edMicrowave = EditorSwitch(Microwave_groupBox, new Rectangle(8, 86, 365, 26), "MICROWAVE",
                (s, e) => ToggleEditorOutput(step => step.MWPower.Power_Enable = !step.MWPower.Power_Enable));

            _edWater = new Button
            {
                Bounds = new Rectangle(8, 118, 365, 26),
                Font = EditorSwitchFont,
                Text = "WATER PUMP OFF",
                BackColor = Color.LightSalmon
            };
            _edWater.Click += (s, e) => ToggleEditorOutput(step => step.Water.Enable = !step.Water.Enable);
            AddEditorView(Microwave_groupBox, _edWater);

            for (int i = 6; i < EditorInputNumbers.Length; i++)
            {
                int x = i == 6 ? 8 : 194;
                CheckBox check = EditorCheck(Microwave_groupBox, new Rectangle(x, 152, 98, 20), EditorInputNames[i]);
                ComboBox combo = EditorCombo(Microwave_groupBox, new Rectangle(x + 99, 151, 80, 21));
                _editorViews.Add(check);
                _editorViews.Add(combo);
                check.BringToFront();
                combo.BringToFront();
                _edInputOn[i] = check;
                _edInputReaction[i] = combo;
            }
        }

        private void BuildEditorSteps(Point origin)
        {
            _edStepsGroup = EditorGroup(_canvas, Shift(new Rectangle(545, 33, 207, 457), origin), "Steps");
            _edStepList = new ListBox
            {
                Bounds = new Rectangle(8, 18, 191, 431),
                Font = EditorListFont,
                DrawMode = DrawMode.OwnerDrawFixed,
                IntegralHeight = false,
                AllowDrop = true,
                SelectionMode = SelectionMode.MultiExtended,
                ItemHeight = EditorListFont.Height + 8
            };
            _edStepList.FontChanged += (s, e) => _edStepList.ItemHeight = Math.Min(255, _edStepList.Font.Height + 8);
            _edStepList.DrawItem += EditorStepList_DrawItem;
            _edStepList.SelectedIndexChanged += EditorStepList_SelectionChanged;
            _edStepList.MouseDown += EditorStepList_MouseDown;
            _edStepList.KeyDown += EditorStepList_KeyDown;
            _edStepList.ContextMenuStrip = BuildEditorStepMenu();
            _edStepList.MouseUp += (s, e) => _editorDragIndex = -1;
            _edStepList.MouseMove += EditorStepList_MouseMove;
            _edStepList.DragOver += EditorStepList_DragOver;
            _edStepList.DragLeave += (s, e) => ClearEditorDropMarker();
            _edStepList.DragDrop += EditorStepList_DragDrop;
            _edStepsGroup.Controls.Add(_edStepList);

            _edStepGroup = EditorGroup(_canvas, Shift(new Rectangle(545, 492, 207, 266), origin), "Step");
            GroupBox nameBox = EditorGroup(_edStepGroup, new Rectangle(6, 16, 195, 46), "Step Name");
            _edStepName = new TextBox
            {
                Bounds = new Rectangle(6, 16, 183, 24),
                Font = EditorLimitFont
            };
            _edStepName.TextChanged += (s, e) =>
            {
                if (_editorLoading || _editorStep == null)
                    return;
                _editorStep.StepName = _edStepName.Text;
                EditorChanged();
            };
            nameBox.Controls.Add(_edStepName);

            _edInsertBefore = EditorButton(_edStepGroup, new Rectangle(6, 72, 95, 30), "Insert Before", (s, e) => InsertEditorStep(0));
            _edInsertAfter = EditorButton(_edStepGroup, new Rectangle(106, 72, 95, 30), "Insert After", (s, e) => InsertEditorStep(1));
            _edMoveUp = EditorButton(_edStepGroup, new Rectangle(6, 108, 95, 30), "Move Up", (s, e) => MoveEditorStepBy(-1));
            _edMoveDown = EditorButton(_edStepGroup, new Rectangle(106, 108, 95, 30), "Move Down", (s, e) => MoveEditorStepBy(1));
            _edCopy = EditorButton(_edStepGroup, new Rectangle(6, 144, 95, 30), "Copy Values", (s, e) => CopyEditorStep());
            _edPaste = EditorButton(_edStepGroup, new Rectangle(106, 144, 95, 30), "Paste Values", (s, e) => PasteEditorStep());
            _edCopyOnInsert = new CheckBox
            {
                AutoSize = true,
                Location = new Point(8, 182),
                Text = "Copy settings to new step",
                Font = EditorButtonFont,
                UseVisualStyleBackColor = true
            };
            _edStepGroup.Controls.Add(_edCopyOnInsert);
            _edStepGroup.Layout += (s, e) => CenterCopyOnInsert();
            _edStepGroup.SizeChanged += (s, e) => CenterCopyOnInsert();
            _edCopyOnInsert.SizeChanged += (s, e) => CenterCopyOnInsert();
            _edDelete = EditorButton(_edStepGroup, new Rectangle(6, 224, 195, 30), "Delete Step", (s, e) => DeleteEditorStep());
        }

        private void BuildEditorRecipe(Point origin)
        {
            _edRecipeGroup = EditorGroup(_canvas, Shift(new Rectangle(755, 492, 381, 52), origin), "Recipe");
            _edRecipeName = EditorLabel(_edRecipeGroup, new Rectangle(8, 19, 106, 24), "", EditorNameFont, ContentAlignment.MiddleLeft);
            _edRecipeName.AutoEllipsis = true;
            _edNew = EditorButton(_edRecipeGroup, new Rectangle(118, 17, 54, 28), "New", (s, e) => NewEditorRecipe());
            _edOpen = EditorButton(_edRecipeGroup, new Rectangle(175, 17, 60, 28), "Open", (s, e) => OpenEditorRecipe());
            _edSave = EditorButton(_edRecipeGroup, new Rectangle(238, 17, 58, 28), "Save", (s, e) => SaveEditorRecipe());
            _edSaveAs = EditorButton(_edRecipeGroup, new Rectangle(299, 17, 76, 28), "Save As", (s, e) => SaveEditorRecipeAs());

            _edTimingGroup = EditorGroup(_canvas, Shift(new Rectangle(755, 545, 381, 213), origin), "Recipe Settings");

            GroupBox duration = EditorGroup(_edTimingGroup, new Rectangle(6, 16, 236, 58), "Step Duration (h : m : s)");
            _edHours = EditorTime(duration, new Rectangle(8, 22, 64, 26), 1000);
            EditorLabel(duration, new Rectangle(72, 22, 12, 26), ":", EditorValueFont, ContentAlignment.MiddleCenter);
            _edMinutes = EditorTime(duration, new Rectangle(84, 22, 64, 26), 59);
            EditorLabel(duration, new Rectangle(148, 22, 12, 26), ":", EditorValueFont, ContentAlignment.MiddleCenter);
            _edSeconds = EditorTime(duration, new Rectangle(160, 22, 64, 26), 59);
            _edSeconds.CarryTo = _edMinutes;
            _edMinutes.CarryTo = _edHours;

            GroupBox total = EditorGroup(_edTimingGroup, new Rectangle(248, 16, 127, 58), "Recipe Duration");
            _edTotal = EditorLabel(total, new Rectangle(4, 22, 119, 26), "", EditorValueFont, ContentAlignment.MiddleCenter);

            _edPause = EditorCheck(_edTimingGroup, new Rectangle(10, 80, 232, 20), "Pause until resume");
            _edPause.Font = EditorLimitFont;

            GroupBox comment = EditorGroup(_edTimingGroup, new Rectangle(6, 104, 369, 103), "Recipe Comment");
            _edComment = new TextBox
            {
                Bounds = new Rectangle(6, 16, 357, 81),
                Font = EditorButtonFont,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                AcceptsReturn = true
            };
            _edComment.TextChanged += (s, e) =>
            {
                if (_editorLoading || _editorSteps.Count == 0)
                    return;
                _editorSteps[0].StepComments = _edComment.Text;
                EditorChanged();
            };
            comment.Controls.Add(_edComment);
        }

        private static Rectangle Shift(Rectangle design, Point origin)
        {
            design.Offset(-origin.X, -origin.Y);
            return design;
        }

        private void AddEditorView(Control parent, Control view)
        {
            parent.Controls.Add(view);
            view.BringToFront();
            _editorViews.Add(view);
        }

        private GroupBox EditorGroup(Control parent, Rectangle bounds, string text)
        {
            GroupBox box = new GroupBox { Bounds = bounds, Text = text };
            if (parent == _canvas)
                box.BackColor = SystemColors.GradientActiveCaption;
            else if (parent == Gas_groupBox || parent == Vacuum_groupBox || parent == Microwave_groupBox)
                box.BackColor = SystemColors.InactiveCaption;
            if (parent == _canvas || parent == Gas_groupBox || parent == Vacuum_groupBox || parent == Microwave_groupBox)
                AddEditorView(parent, box);
            else
                parent.Controls.Add(box);
            return box;
        }

        private NumericUpDown EditorSpinner(Control parent, Rectangle bounds, Font font, decimal max, int decimals, decimal increment)
        {
            NumericUpDown spinner = new NumericUpDown
            {
                Font = font,
                Minimum = 0,
                Maximum = max,
                DecimalPlaces = decimals,
                Increment = increment,
                TextAlign = HorizontalAlignment.Center,
                Bounds = bounds
            };
            spinner.ValueChanged += EditorValue_Changed;
            parent.Controls.Add(spinner);
            return spinner;
        }

        private TimeSpinner EditorTime(Control parent, Rectangle bounds, int max)
        {
            TimeSpinner spinner = new TimeSpinner
            {
                Font = EditorValueFont,
                Minimum = 0,
                Maximum = max,
                Bounds = bounds
            };
            spinner.ValueChanged += EditorValue_Changed;
            parent.Controls.Add(spinner);
            return spinner;
        }

        private CheckBox EditorCheck(Control parent, Rectangle bounds, string text)
        {
            CheckBox check = new CheckBox
            {
                AutoSize = false,
                Bounds = bounds,
                Text = text,
                Font = EditorCaptionFont,
                UseVisualStyleBackColor = true
            };
            check.CheckedChanged += EditorValue_Changed;
            parent.Controls.Add(check);
            return check;
        }

        private static Label EditorLabel(Control parent, Rectangle bounds, string text, Font font, ContentAlignment align)
        {
            Label label = new Label
            {
                AutoSize = false,
                Bounds = bounds,
                Text = text,
                Font = font,
                TextAlign = align
            };
            parent.Controls.Add(label);
            return label;
        }

        private static void EditorArrow(Control parent, Rectangle bounds)
        {
            EditorLabel(parent, bounds, "→", EditorArrowFont, ContentAlignment.MiddleCenter);
        }

        private void EditorHeader(Control parent, int columnLeft, int columnWidth, string text)
        {
            int width = TextRenderer.MeasureText(text, EditorCaptionFont).Width + 2;
            Label label = new Label
            {
                AutoSize = false,
                Bounds = new Rectangle(columnLeft + (columnWidth - width) / 2, 3, width, 14),
                Text = text,
                Font = EditorCaptionFont,
                TextAlign = ContentAlignment.MiddleCenter
            };
            AddEditorView(parent, label);
        }

        private void EditorSeparator(Control parent, Rectangle bounds)
        {
            Panel line = new Panel { Bounds = bounds };
            parent.Controls.Add(line);
            _editorSeparators.Add(line);
        }

        private void PaintEditorSeparators()
        {
            foreach (Control line in _editorSeparators)
                line.BackColor = Theme.Current.Border;
        }

        private static Button EditorButton(Control parent, Rectangle bounds, string text, EventHandler click)
        {
            Button button = new Button
            {
                Bounds = bounds,
                Text = text,
                Font = EditorButtonFont,
                UseVisualStyleBackColor = true
            };
            button.Click += click;
            parent.Controls.Add(button);
            return button;
        }

        private Button EditorSwitch(Control parent, Rectangle bounds, string text, EventHandler click)
        {
            Button button = new Button
            {
                Bounds = bounds,
                Text = text,
                Font = EditorSwitchFont,
                UseVisualStyleBackColor = true
            };
            button.Click += click;
            AddEditorView(parent, button);
            return button;
        }

        private Button EditorPumpButton(Control parent, Button like, EventHandler click)
        {
            Button button = new Button
            {
                Bounds = like.Bounds,
                Font = like.Font,
                Text = like.Text,
                BackColor = Color.LightSalmon
            };
            button.Click += click;
            AddEditorView(parent, button);
            return button;
        }

        private void SetupEditorIcons()
        {
            RecipeIcon(_edNew, '\uE8A5', "New recipe (Ctrl+N)");
            RecipeIcon(_edOpen, '\uE838', "Open recipe (Ctrl+O)");
            RecipeIcon(_edSave, '\uE74E', "Save (Ctrl+S)");
            RecipeIcon(_edSaveAs, '\uE792', "Save As");
            _edRecipeGroup.Layout += (s, e) => LayoutRecipeButtons();
            LayoutRecipeButtons();
            StepIcon(_edInsertBefore, '\uE898');
            StepIcon(_edInsertAfter, '\uE896');
            StepIcon(_edMoveUp, '\uE74A');
            StepIcon(_edMoveDown, '\uE74B');
            StepIcon(_edCopy, '\uE8C8');
            StepIcon(_edPaste, '\uE77F');
            StepIcon(_edDelete, '\uE74D');
            PaintEditorSeparators();
            PaintEditorTabs();
        }

        private void RecipeIcon(Button button, char glyph, string tip)
        {
            StepIcon(button, glyph, 18);
            _iconTips.SetToolTip(button, tip);
        }

        private static void CenterCheckOver(CheckBox check, Control under)
        {
            check.AutoSize = true;
            EventHandler center = (s, e) =>
            {
                int left = under.Left + (under.Width - check.Width) / 2;
                if (check.Left != left)
                    check.Left = left;
            };
            check.SizeChanged += center;
            check.LocationChanged += center;
            under.SizeChanged += center;
            under.LocationChanged += center;
            center(null, EventArgs.Empty);
        }

        private void CenterCopyOnInsert()
        {
            int left = (_edStepGroup.ClientSize.Width - _edCopyOnInsert.Width) / 2;
            if (_edCopyOnInsert.Left != left)
                _edCopyOnInsert.Left = left;
        }

        private void LayoutRecipeButtons()
        {
            Button[] buttons = { _edNew, _edOpen, _edSave, _edSaveAs };
            int gap = Math.Max(2, _edSaveAs.Height / 9);
            int right = _edSaveAs.Right;
            for (int i = buttons.Length - 1; i >= 0; i--)
            {
                Button button = buttons[i];
                int image = button.Image == null ? 0 : button.Image.Width;
                int width = image + TextRenderer.MeasureText(button.Text, button.Font).Width + button.Height * 3 / 5;
                Rectangle bounds = new Rectangle(right - width, button.Top, width, button.Height);
                if (button.Bounds != bounds)
                    button.Bounds = bounds;
                right = bounds.Left - gap;
            }
            int label = Math.Max(0, right - _edRecipeName.Left);
            if (_edRecipeName.Width != label)
                _edRecipeName.Width = label;
        }

        private static void StepIcon(Button button, char glyph, int size = 16)
        {
            button.TextImageRelation = TextImageRelation.ImageBeforeText;
            button.ImageAlign = ContentAlignment.MiddleLeft;
            button.TextAlign = ContentAlignment.MiddleLeft;
            Theme.Glyph(button, glyph, size);
            CenterStepIcon(button);
            button.SizeChanged += (s, e) => CenterStepIcon(button);
            button.FontChanged += (s, e) => CenterStepIcon(button);
        }

        private static void CenterStepIcon(Button button)
        {
            if (button.Image == null)
            {
                button.TextAlign = ContentAlignment.MiddleCenter;
                button.Padding = Padding.Empty;
                return;
            }
            int text = TextRenderer.MeasureText(button.Text, button.Font).Width;
            int left = (button.ClientSize.Width - button.Image.Width - text) / 2 - 3;
            button.Padding = new Padding(Math.Max(0, left), 0, 0, 0);
        }

        private void AddEditorMenus()
        {
            ToolStripMenuItem newItem = EditorMenuItem("New", '\uE8A5', Keys.Control | Keys.N, (s, e) => NewEditorRecipe());
            ToolStripMenuItem openItem = EditorMenuItem("Open...", '\uE838', Keys.Control | Keys.O, (s, e) => OpenEditorRecipe());
            ToolStripMenuItem saveItem = EditorMenuItem("Save", '\uE74E', Keys.Control | Keys.S, (s, e) => SaveEditorRecipe());
            ToolStripMenuItem saveAsItem = EditorMenuItem("Save As...", '\uE792', Keys.None, (s, e) => SaveEditorRecipeAs());
            ToolStripMenuItem exitItem = EditorMenuItem("Exit Recipe Editor", '\uF3B1', Keys.None, (s, e) => ExitRecipeEditor());

            ToolStripItem[] items = { newItem, openItem, saveItem, saveAsItem, new ToolStripSeparator(), exitItem };
            foreach (ToolStripItem item in items)
            {
                item.Available = false;
                fileToolStripMenuItem.DropDownItems.Add(item);
                _editorFileItems.Add(item);
            }
        }

        private ToolStripMenuItem EditorMenuItem(string text, char glyph, Keys keys, EventHandler click)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text) { ShortcutKeys = keys };
            Theme.Glyph(item, glyph, 20);
            item.Click += (s, e) =>
            {
                if (_editorMode)
                    click(s, e);
            };
            return item;
        }

        private void AddEditorToolbarButton()
        {
            _editorCloseButton = new ToolStripMenuItem("Close Editor");
            StyleToolbarItem(_editorCloseButton, '\uE72B');
            _editorCloseButton.Click += (s, e) => ExitRecipeEditor();
            _editorCloseButton.Available = false;
            menuStrip1.Items.Insert(menuStrip1.Items.IndexOf(fileToolStripMenuItem), _editorCloseButton);

            _editorUndoButton = EditorToolbarButton("Undo", '\uE7A7', Keys.Control | Keys.Z, UndoEditor);
            _editorRedoButton = EditorToolbarButton("Redo", '\uE7A6', Keys.Control | Keys.Y, RedoEditor);
            _editorUndoSeparators = new[]
            {
                new ToolStripSeparator { Available = false },
                new ToolStripSeparator { Available = false }
            };
            int index = menuStrip1.Items.IndexOf(fileToolStripMenuItem) + 1;
            ToolStripItem[] items = { _editorUndoSeparators[0], _editorUndoButton, _editorRedoButton, _editorUndoSeparators[1] };
            for (int i = 0; i < items.Length; i++)
                menuStrip1.Items.Insert(index + i, items[i]);
        }

        private void ShowEditorUndoBar(bool show)
        {
            _editorUndoButton.Available = show;
            _editorRedoButton.Available = show;
            foreach (ToolStripSeparator separator in _editorUndoSeparators)
                separator.Available = show;
            UpdateEditorUndoButtons();
        }

        private ToolStripMenuItem EditorToolbarButton(string text, char glyph, Keys keys, Action click)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text)
            {
                ShortcutKeys = keys,
                ShowShortcutKeys = false,
                ToolTipText = text + " (" + new KeysConverter().ConvertToString(keys) + ")",
                Available = false,
                Enabled = false
            };
            StyleToolbarItem(item, glyph);
            item.Click += (s, e) =>
            {
                if (_editorMode)
                    click();
            };
            return item;
        }

        private void EnterRecipeEditor()
        {
            if (_editorMode)
                return;

            Cursor previous = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            BeginWorkspaceUpdate();
            try
            {
                EnterRecipeEditorCore();
            }
            finally
            {
                EndWorkspaceUpdate();
                Cursor.Current = previous;
            }
        }

        private void EnterRecipeEditorCore()
        {
            _editorMode = true;

            foreach (ToolStripItem item in menuStrip1.Items)
            {
                if (item == fileToolStripMenuItem || item == aboutToolStripMenuItem || item == _minimizeMenu
                    || item == _closeMenu || item == _editorCloseButton
                    || item == _editorUndoButton || item == _editorRedoButton
                    || Array.IndexOf(_editorUndoSeparators, item) >= 0)
                    continue;
                _editorHiddenItems[item] = item.Available;
                item.Available = false;
            }
            _editorCloseButton.Available = true;
            ShowEditorUndoBar(true);

            foreach (ToolStripItem item in fileToolStripMenuItem.DropDownItems)
            {
                if (_editorFileItems.Contains(item))
                    continue;
                _editorHiddenItems[item] = item.Available;
                item.Available = false;
            }
            foreach (ToolStripItem item in _editorFileItems)
                item.Available = true;

            foreach (Control control in _editorHideList)
            {
                _editorHiddenControls[control] = control.Visible;
                control.Visible = false;
            }
            foreach (Control view in _editorViews)
                view.Visible = true;
            _gasSectionTitle = Gas_groupBox.Text;
            Gas_groupBox.Text = "";

            ApplyManualRunGate();
            LayoutWorkspace();

            if (_editorParked)
            {
                _editorParked = false;
                ShowEditorStep(_editorIndex);
                return;
            }

            ClearEditorRecipe();
            if (_recipePath != null && File.Exists(_recipePath))
                LoadEditorRecipe(_recipePath, false);
        }

        private void ParkRecipeEditor()
        {
            if (!_editorMode)
                return;
            LeaveRecipeEditor();
            _editorParked = true;
        }

        private bool ExitRecipeEditor()
        {
            if (!_editorMode)
                return true;
            if (!ConfirmEditorDiscard("closing the editor"))
                return false;

            LeaveRecipeEditor();
            ClearEditorRecipe();
            return true;
        }

        private void LeaveRecipeEditor()
        {
            Cursor previous = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            BeginWorkspaceUpdate();
            try
            {
                LeaveRecipeEditorCore();
            }
            finally
            {
                EndWorkspaceUpdate();
                Cursor.Current = previous;
            }
        }

        private void LeaveRecipeEditorCore()
        {
            _editorMode = false;

            foreach (ToolStripItem item in _editorFileItems)
                item.Available = false;
            foreach (KeyValuePair<ToolStripItem, bool> pair in _editorHiddenItems)
                pair.Key.Available = pair.Value;
            _editorHiddenItems.Clear();
            _editorCloseButton.Available = false;
            ShowEditorUndoBar(false);
            _closeMenu.Available = _fullScreen;

            foreach (Control view in _editorViews)
                view.Visible = false;
            Gas_groupBox.Text = _gasSectionTitle;
            foreach (KeyValuePair<Control, bool> pair in _editorHiddenControls)
                pair.Key.Visible = pair.Value;
            _editorHiddenControls.Clear();

            ApplyManualRunGate();
            LayoutWorkspace();
            UpdateTrendButtons();
            UpdateValves();
            UpdatePumps();
            UpdateTurboPump();
            UpdateMicrowaveSection();
        }

        private void ClearEditorRecipe()
        {
            _editorSteps = new List<StepItemData>();
            _editorStep = null;
            _editorIndex = -1;
            _editorPath = "";
            _editorSavedXml = DataSerializer.ToXml(_editorSteps);
            FillEditorStepList(-1);
            ResetEditorUndo();
        }

        private void FillEditorStepList(int select, int length = 1)
        {
            List<int> selected = new List<int>();
            for (int i = 0; i < Math.Max(1, length); i++)
                selected.Add(select + i);
            FillEditorStepList(select, selected);
        }

        private void FillEditorStepList(int show, IList<int> selected)
        {
            int count = _editorSteps.Count;
            int top = _edStepList.TopIndex;
            _editorSelecting = true;
            try
            {
                _edStepList.BeginUpdate();
                _edStepList.Items.Clear();
                foreach (StepItemData step in _editorSteps)
                    _edStepList.Items.Add(step.StepName ?? "");
                if (count > 0)
                {
                    show = Math.Max(0, Math.Min(count - 1, show));
                    foreach (int index in selected)
                        if (index >= 0 && index < count)
                            _edStepList.SetSelected(index, true);
                    _edStepList.SetSelected(show, true);
                    _edStepList.TopIndex = Math.Max(0, Math.Min(top, count - 1));
                }
                _edStepList.EndUpdate();
            }
            finally
            {
                _editorSelecting = false;
            }

            if (count == 0)
            {
                ShowEditorStep(-1);
                return;
            }

            EnsureEditorStepVisible(show);
            ShowEditorStep(show);
        }

        private void EnsureEditorStepVisible(int index)
        {
            int rows = Math.Max(1, _edStepList.ClientSize.Height / Math.Max(1, _edStepList.ItemHeight));
            if (index < _edStepList.TopIndex)
                _edStepList.TopIndex = index;
            else if (index >= _edStepList.TopIndex + rows)
                _edStepList.TopIndex = Math.Max(0, index - rows + 1);
        }

        private void EditorStepList_SelectionChanged(object sender, EventArgs e)
        {
            if (_editorSelecting)
                return;

            int count = _editorSteps.Count;
            ListBox.SelectedIndexCollection selected = _edStepList.SelectedIndices;
            if (selected.Count == 0)
            {
                if (_editorIndex >= 0 && _editorIndex < count && _editorIndex < _edStepList.Items.Count)
                {
                    _editorSelecting = true;
                    _edStepList.SetSelected(_editorIndex, true);
                    _editorSelecting = false;
                }
                return;
            }

            int show = selected[0];
            if (selected.Count > 1)
            {
                int click = Control.MouseButtons == MouseButtons.None
                    ? -1 : _edStepList.IndexFromPoint(_edStepList.PointToClient(Cursor.Position));
                if (click >= 0 && click < count && _edStepList.GetSelected(click))
                    show = click;
                else if (_editorIndex >= 0 && _editorIndex < count && _edStepList.GetSelected(_editorIndex))
                    show = _editorIndex;
            }

            if (show != _editorIndex)
                ShowEditorStep(show);
            else
                SetEditorEnabled();
        }

        private List<int> EditorSelection()
        {
            List<int> list = new List<int>();
            foreach (int index in _edStepList.SelectedIndices)
                if (index >= 0 && index < _editorSteps.Count)
                    list.Add(index);
            list.Sort();
            if (list.Count == 0 && _editorIndex >= 0 && _editorIndex < _editorSteps.Count)
                list.Add(_editorIndex);
            return list;
        }

        private void ShowEditorStep(int index)
        {
            _editorStep = index >= 0 && index < _editorSteps.Count ? _editorSteps[index] : null;
            bool has = _editorStep != null;
            _editorIndex = has ? index : -1;

            _editorLoading = true;
            try
            {
                StepItemData step = _editorStep ?? new StepItemData();
                for (int i = 0; i < _edGasInit.Length; i++)
                {
                    StepItemData.MFCStruct gas = EditorGas(step, i);
                    SetEditorValue(_edGasInit[i], gas.InitialValue);
                    SetEditorValue(_edGasEnd[i], gas.EndValue);
                    _edGasAlarmOn[i].Checked = gas.AlarmEnable;
                    _edGasAbortOn[i].Checked = gas.AbortEnable;
                    SetEditorValue(_edGasAlarm[i], gas.AlarmValue);
                    SetEditorValue(_edGasAbort[i], gas.AbortValue);
                }

                SetEditorValue(_edChamberInit, step.Chamber.InitialValue);
                SetEditorValue(_edChamberEnd, step.Chamber.EndValue);
                _edChamberAlarmOn.Checked = step.Chamber.AlarmEnable;
                _edChamberAbortOn.Checked = step.Chamber.AbortEnable;
                SetEditorValue(_edChamberAlarm, step.Chamber.AlarmValue);
                SetEditorValue(_edChamberAbort, step.Chamber.AbortValue);

                _edDirectOn.Checked = step.Chamber.DirectPIDEnable;
                SetEditorValue(_edDirect, step.Chamber.DirectPIDValue);

                _edTempAlarmOn[0].Checked = step.TempSample.AlarmEnable;
                SetEditorValue(_edTempSet[0], (double)step.TempSample.SetValue);
                SetEditorValue(_edTempAlarm[0], (double)step.TempSample.AlarmValue);
                for (int i = 1; i < _edTempSet.Length; i++)
                {
                    StepItemData.CheckStruct water = EditorWater(step, i);
                    SetEditorValue(_edTempSet[i], (double)water.SetValue);
                    _edTempAlarmOn[i].Checked = water.AlarmEnable;
                    _edTempAbortOn[i].Checked = water.AbortEnable;
                    SetEditorValue(_edTempAlarm[i], (double)water.AlarmValue);
                    SetEditorValue(_edTempAbort[i], (double)water.AbortValue);
                }

                for (int i = 0; i < _edInputOn.Length; i++)
                {
                    StepItemData.InputCheckStruct input = EditorInput(step, EditorInputNumbers[i]);
                    _edInputOn[i].Checked = input.Enable;
                    _edInputReaction[i].SelectedIndex = input.Reaction == 1 ? 1 : 0;
                }

                SetEditorValue(_edMwInit, step.MWPower.IncidentInitialValue);
                SetEditorValue(_edMwEnd, step.MWPower.IncidentEndValue);
                _edReflAlarmOn.Checked = step.MWPower.ReflectedAlarmEnable;
                _edReflAbortOn.Checked = step.MWPower.ReflectedAbortEnable;
                SetEditorValue(_edReflAlarm, step.MWPower.ReflectedAlarmValue);
                SetEditorValue(_edReflAbort, step.MWPower.ReflectedAbortValue);

                SetEditorValue(_edHours, (int)step.StepDuration.TotalHours);
                SetEditorValue(_edMinutes, step.StepDuration.Minutes);
                SetEditorValue(_edSeconds, step.StepDuration.Seconds);
                _edPause.Checked = step.bStepPause;

                _edStepName.Text = has ? step.StepName : "";
                _edComment.Text = _editorSteps.Count > 0 ? _editorSteps[0].StepComments : "";
            }
            finally
            {
                _editorLoading = false;
            }

            SetEditorEnabled();
            ShowEditorOutputs();
            ShowEditorSummary();
        }

        private void SetEditorEnabled()
        {
            bool has = _editorStep != null;
            int count = _editorSteps.Count;
            List<int> selection = EditorSelection();

            foreach (Control view in _editorViews)
                if (view != _edRecipeGroup)
                    view.Enabled = has;

            _edMoveUp.Enabled = has && CanMoveEditorSteps(selection, -1);
            _edMoveDown.Enabled = has && CanMoveEditorSteps(selection, 1);
            _edDelete.Enabled = has && selection.Count < count;
            _edPaste.Enabled = has && _editorClipboard.Count > 0;
            _edSave.Enabled = count > 0;
            _edSaveAs.Enabled = count > 0;
        }

        private static StepItemData.MFCStruct EditorGas(StepItemData step, int index)
        {
            switch (index)
            {
                case 0: return step.H2;
                case 1: return step.CH4;
                case 2: return step.N2;
                case 3: return step.O2;
                case 4: return step.AR;
                default: return step.H2_2;
            }
        }

        private static StepItemData.CheckStruct EditorWater(StepItemData step, int row)
        {
            switch (row)
            {
                case 1: return step.TempStageH2O;
                case 2: return step.TempChamberH2O;
                case 3: return step.TempInternalH2O;
                default: return step.TempExternalH2O;
            }
        }

        private static void SetEditorWater(StepItemData step, int row, StepItemData.CheckStruct value)
        {
            switch (row)
            {
                case 1: step.TempStageH2O = value; break;
                case 2: step.TempChamberH2O = value; break;
                case 3: step.TempInternalH2O = value; break;
                default: step.TempExternalH2O = value; break;
            }
        }

        private static StepItemData.InputCheckStruct EditorInput(StepItemData step, int number)
        {
            switch (number)
            {
                case 1: return step.Input_1;
                case 2: return step.Input_2;
                case 3: return step.Input_3;
                case 4: return step.Input_4;
                case 5: return step.Input_5;
                case 6: return step.Input_6;
                case 9: return step.Input_9;
                default: return step.Input_10;
            }
        }

        private static void SetEditorInput(StepItemData step, int number, StepItemData.InputCheckStruct value)
        {
            switch (number)
            {
                case 1: step.Input_1 = value; break;
                case 2: step.Input_2 = value; break;
                case 3: step.Input_3 = value; break;
                case 4: step.Input_4 = value; break;
                case 5: step.Input_5 = value; break;
                case 6: step.Input_6 = value; break;
                case 9: step.Input_9 = value; break;
                default: step.Input_10 = value; break;
            }
        }

        private static void SetEditorValue(NumericUpDown spinner, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                value = 0;
            decimal d = value > (double)spinner.Maximum ? spinner.Maximum
                : value < (double)spinner.Minimum ? spinner.Minimum
                : (decimal)value;
            spinner.Value = Math.Round(d, spinner.DecimalPlaces);
        }

        private void EditorValue_Changed(object sender, EventArgs e)
        {
            if (_editorLoading || _editorStep == null)
                return;

            StepItemData step = _editorStep;
            for (int i = 0; i < _edGasInit.Length; i++)
            {
                StepItemData.MFCStruct gas = EditorGas(step, i);
                gas.InitialValue = (double)_edGasInit[i].Value;
                gas.EndValue = (double)_edGasEnd[i].Value;
                gas.AlarmEnable = _edGasAlarmOn[i].Checked;
                gas.AbortEnable = _edGasAbortOn[i].Checked;
                gas.AlarmValue = (double)_edGasAlarm[i].Value;
                gas.AbortValue = (double)_edGasAbort[i].Value;
            }

            step.Chamber.InitialValue = (double)_edChamberInit.Value;
            step.Chamber.EndValue = (double)_edChamberEnd.Value;
            step.Chamber.AlarmEnable = _edChamberAlarmOn.Checked;
            step.Chamber.AbortEnable = _edChamberAbortOn.Checked;
            step.Chamber.AlarmValue = (int)_edChamberAlarm.Value;
            step.Chamber.AbortValue = (int)_edChamberAbort.Value;

            step.Chamber.DirectPIDEnable = _edDirectOn.Checked;
            step.Chamber.DirectPIDValue = (int)_edDirect.Value;

            step.TempSample.SetValue = _edTempSet[0].Value;
            step.TempSample.AlarmEnable = _edTempAlarmOn[0].Checked;
            step.TempSample.AlarmValue = _edTempAlarm[0].Value;
            for (int i = 1; i < _edTempSet.Length; i++)
            {
                StepItemData.CheckStruct water = EditorWater(step, i);
                water.SetValue = _edTempSet[i].Value;
                water.AlarmEnable = _edTempAlarmOn[i].Checked;
                water.AbortEnable = _edTempAbortOn[i].Checked;
                water.AlarmValue = _edTempAlarm[i].Value;
                water.AbortValue = _edTempAbort[i].Value;
                SetEditorWater(step, i, water);
            }

            for (int i = 0; i < _edInputOn.Length; i++)
            {
                StepItemData.InputCheckStruct input = EditorInput(step, EditorInputNumbers[i]);
                input.Enable = _edInputOn[i].Checked;
                input.Reaction = _edInputReaction[i].SelectedIndex == 1 ? 1 : 0;
                SetEditorInput(step, EditorInputNumbers[i], input);
            }

            step.MWPower.IncidentInitialValue = (double)_edMwInit.Value;
            step.MWPower.IncidentEndValue = (double)_edMwEnd.Value;
            step.MWPower.ReflectedAlarmEnable = _edReflAlarmOn.Checked;
            step.MWPower.ReflectedAbortEnable = _edReflAbortOn.Checked;
            step.MWPower.ReflectedAlarmValue = (double)_edReflAlarm.Value;
            step.MWPower.ReflectedAbortValue = (double)_edReflAbort.Value;

            step.StepDuration = new TimeSpan((int)_edHours.Value, (int)_edMinutes.Value, (int)_edSeconds.Value);
            step.bStepPause = _edPause.Checked;

            EditorChanged();
        }

        private void ToggleEditorOutput(Action<StepItemData> toggle)
        {
            if (!_editorMode || _editorStep == null)
                return;
            toggle(_editorStep);
            ShowEditorOutputs();
            EditorChanged();
        }

        private bool EditorValveClick(PictureBox box)
        {
            if (!_editorMode)
                return false;
            if (_editorStep == null)
                return true;

            int index = Array.IndexOf(_gasValveBox, box);
            if (index >= 0)
            {
                _editorStep.bDO[index] = !_editorStep.bDO[index];
            }
            else
            {
                index = Array.IndexOf(_vacuumValveBox, box);
                if (index < 0)
                    return true;
                SetEditorVacuumValve(_editorStep, index, !StepVacuumValves(_editorStep)[index]);
            }

            ShowEditorOutputs();
            EditorChanged();
            return true;
        }

        private static void SetEditorVacuumValve(StepItemData step, int index, bool open)
        {
            switch (index)
            {
                case 5:
                    step.bDO_2[5] = open;
                    step.bDO_2[6] = !open;
                    break;
                case 6:
                    step.bDO_2[7] = open;
                    break;
                default:
                    step.bDO_2[index] = open;
                    break;
            }
        }

        private void ShowEditorOutputs()
        {
            StepItemData step = _editorStep;

            for (int i = 0; i < _gasValveBox.Length; i++)
                ShowValve(_gasValveBox[i], step != null && step.bDO[i]);

            bool[] vacuum = step != null ? StepVacuumValves(step) : new bool[PLC210VacuumClient.ValveCount];
            for (int i = 0; i < _vacuumValveBox.Length; i++)
                if (_vacuumValveBox[i] != null)
                    ShowValve(_vacuumValveBox[i], vacuum[i]);

            ShowEditorPump(_edForeVac, step != null && step.ForeVacPump.Enable, "PUMP ON", "PUMP OFF");
            ShowEditorPump(_edTurbo, step != null && step.HiVacPump.Enable, "TURBO PUMP ON", "TURBO PUMP OFF");
            ShowEditorPump(_edWater, step != null && step.Water.Enable, "WATER PUMP ON", "WATER PUMP OFF");
            ShowEditorSwitch(_edMicrowave, step != null && step.MWPower.Power_Enable);
        }

        private void ShowEditorPump(Button button, bool on, string onText, string offText)
        {
            button.Text = on ? onText : offText;
            button.BackColor = on ? Res.OnGreen : Color.LightSalmon;
            FitButtonText(button);
        }

        private static void ShowEditorSwitch(Button button, bool on)
        {
            button.BackColor = on ? Res.OnGreen : Theme.Current.ButtonBack;
        }

        private void EditorChanged()
        {
            _edStepList.Invalidate();
            ShowEditorTotals();
            _editorUndoPending = true;
            _editorUndoChangeIndex = _editorIndex;
            UpdateEditorUndoButtons();

            if (_editorNameTimer == null)
            {
                _editorNameTimer = new Timer { Interval = EditorNameCheckMs };
                _editorNameTimer.Tick += (s, e) =>
                {
                    _editorNameTimer.Stop();
                    CommitEditorUndo();
                    if (_editorMode)
                        ShowEditorName();
                };
            }
            _editorNameTimer.Stop();
            _editorNameTimer.Start();
        }

        private void ShowEditorSummary()
        {
            if (_editorNameTimer != null)
                _editorNameTimer.Stop();
            CommitEditorUndo();
            ShowEditorTotals();
            ShowEditorName();
        }

        private void ResetEditorUndo()
        {
            _editorUndo.Clear();
            _editorRedo.Clear();
            _editorUndoPending = false;
            _editorUndoBase = DataSerializer.ToXml(_editorSteps);
            _editorUndoBaseIndex = _editorIndex;
            UpdateEditorUndoButtons();
        }

        private void CommitEditorUndo()
        {
            if (!_editorUndoPending)
                return;
            _editorUndoPending = false;

            string xml = DataSerializer.ToXml(_editorSteps);
            if (xml != _editorUndoBase)
            {
                _editorUndo.Add(new KeyValuePair<string, int>(_editorUndoBase, _editorUndoBaseIndex));
                if (_editorUndo.Count > EditorUndoLimit)
                    _editorUndo.RemoveAt(0);
                _editorRedo.Clear();
                _editorUndoBase = xml;
            }
            _editorUndoBaseIndex = _editorUndoChangeIndex;
            UpdateEditorUndoButtons();
        }

        private void UndoEditor()
        {
            CommitEditorUndo();
            if (_editorUndo.Count == 0)
                return;

            int show = _editorUndoBaseIndex;
            _editorRedo.Add(new KeyValuePair<string, int>(_editorUndoBase, _editorUndoBaseIndex));
            KeyValuePair<string, int> state = _editorUndo[_editorUndo.Count - 1];
            _editorUndo.RemoveAt(_editorUndo.Count - 1);
            RestoreEditorState(state, show);
        }

        private void RedoEditor()
        {
            CommitEditorUndo();
            if (_editorRedo.Count == 0)
                return;

            _editorUndo.Add(new KeyValuePair<string, int>(_editorUndoBase, _editorUndoBaseIndex));
            KeyValuePair<string, int> state = _editorRedo[_editorRedo.Count - 1];
            _editorRedo.RemoveAt(_editorRedo.Count - 1);
            RestoreEditorState(state, state.Value);
        }

        private void RestoreEditorState(KeyValuePair<string, int> state, int show)
        {
            List<StepItemData> steps;
            try
            {
                steps = DataSerializer.FromXml(state.Key);
            }
            catch (Exception)
            {
                ResetEditorUndo();
                return;
            }

            _editorSteps = steps;
            _editorUndoBase = state.Key;
            _editorUndoBaseIndex = state.Value;
            _editorUndoPending = false;
            FillEditorStepList(show);
            UpdateEditorUndoButtons();
        }

        private void UpdateEditorUndoButtons()
        {
            if (_editorUndoButton == null)
                return;
            bool undo = _editorMode && (_editorUndo.Count > 0 || _editorUndoPending);
            bool redo = _editorMode && _editorRedo.Count > 0 && !_editorUndoPending;
            if (_editorUndoButton.Enabled != undo)
                _editorUndoButton.Enabled = undo;
            if (_editorRedoButton.Enabled != redo)
                _editorRedoButton.Enabled = redo;
        }

        private void ShowEditorTotals()
        {
            TimeSpan total = TimeSpan.Zero;
            foreach (StepItemData step in _editorSteps)
                total += step.StepDuration;

            int count = _editorSteps.Count;
            SetEditorText(_edStepsGroup, count > 0
                ? "Steps (" + count.ToString(CultureInfo.InvariantCulture) + ")"
                : "Steps");
            SetEditorText(_edTotal, count > 0
                ? total.ToString(@"dd\.hh\:mm\:ss", CultureInfo.InvariantCulture)
                : "---");
        }

        private void ShowEditorName()
        {
            if (_editorSteps.Count == 0)
            {
                SetEditorText(_edRecipeName, "New or Open a recipe");
                return;
            }

            string name = _editorPath != "" ? Path.GetFileNameWithoutExtension(_editorPath) : "Untitled";
            SetEditorText(_edRecipeName, IsEditorModified() ? name + " (Unsaved)" : name);
        }

        private static void SetEditorText(Control control, string text)
        {
            if (control.Text != text)
                control.Text = text;
        }

        private bool IsEditorModified()
        {
            return _editorSteps.Count > 0 && DataSerializer.ToXml(_editorSteps) != _editorSavedXml;
        }

        private void MarkEditorSaved()
        {
            _editorSavedXml = DataSerializer.ToXml(_editorSteps);
            ShowEditorSummary();
        }

        private static StepItemData NewEditorStep(string name)
        {
            StepItemData step = new StepItemData();
            step.GCF.H2 = 1.0;
            step.GCF.N2 = 1.0;
            step.GCF.CH4 = 1.0;
            step.GCF.O2 = 1.0;
            step.GCF.AR = 1.0;
            step.GCF.H2_2 = 1.0;
            step.MWPower.IncidentInitialValue = EditorMwMinKw;
            step.MWPower.IncidentEndValue = EditorMwMinKw;
            step.StepName = name;
            return step;
        }

        private static void RaiseEditorMwToMin(List<StepItemData> steps)
        {
            foreach (StepItemData step in steps)
            {
                if (!(step.MWPower.IncidentInitialValue >= EditorMwMinKw))
                    step.MWPower.IncidentInitialValue = EditorMwMinKw;
                if (!(step.MWPower.IncidentEndValue >= EditorMwMinKw))
                    step.MWPower.IncidentEndValue = EditorMwMinKw;
            }
        }

        private static StepItemData CloneEditorStep(StepItemData source)
        {
            StepItemData copy = (StepItemData)source.Clone();
            if (source.Bubbler != null)
                copy.Bubbler = (StepItemData.BubblerClass)source.Bubbler.Clone();
            return copy;
        }

        private void NewEditorRecipe()
        {
            if (!ConfirmEditorDiscard("creating a new recipe"))
                return;

            List<StepItemData> steps = new List<StepItemData> { NewEditorStep("Step") };
            steps[0].StepComments = "The recipe was created on "
                + DateTime.Now.ToString("dd MMM yyyy HH:mm ", new CultureInfo("en-US"));

            _editorSteps = steps;
            _editorPath = "";
            MarkEditorSaved();
            FillEditorStepList(0);
            ResetEditorUndo();
            _edStepList.Focus();
        }

        private void OpenEditorRecipe()
        {
            if (!ConfirmEditorDiscard("opening another recipe"))
                return;

            Directory.CreateDirectory(RecipeFolder);
            using (OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "xml files (*.xml)|*.xml|All files (*.*)|*.*",
                Title = "Open a recipe",
                InitialDirectory = EditorFolder()
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                LoadEditorRecipe(dialog.FileName, true);
            }
        }

        private string EditorFolder()
        {
            if (_editorPath != "")
            {
                string folder = Path.GetDirectoryName(_editorPath);
                if (Directory.Exists(folder))
                    return folder;
            }
            return RecipeFolder;
        }

        private bool LoadEditorRecipe(string path, bool showErrors)
        {
            Cursor previous = Cursor.Current;
            List<StepItemData> loaded;
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                loaded = (List<StepItemData>)DataSerializer.Deserialization(path);
            }
            catch (Exception ex)
            {
                Cursor.Current = previous;
                if (showErrors)
                    MessageBox.Show(this, "Can't read the recipe:\r\n\r\n" + ex.Message, EditorCaption,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (loaded == null || loaded.Count == 0)
            {
                Cursor.Current = previous;
                if (showErrors)
                    MessageBox.Show(this, "The recipe has no steps.", EditorCaption,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            _editorSteps = loaded;
            _editorPath = path;
            MarkEditorSaved();
            RaiseEditorMwToMin(_editorSteps);
            FillEditorStepList(0);
            ResetEditorUndo();
            Cursor.Current = previous;
            return true;
        }

        private bool SaveEditorRecipe()
        {
            if (_editorSteps.Count == 0)
                return false;
            if (_editorPath == "")
                return SaveEditorRecipeAs();
            return WriteEditorRecipe(_editorPath);
        }

        private bool SaveEditorRecipeAs()
        {
            if (_editorSteps.Count == 0)
                return false;

            Directory.CreateDirectory(RecipeFolder);
            using (SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "xml files (*.xml)|*.xml|All files (*.*)|*.*",
                InitialDirectory = EditorFolder(),
                FileName = _editorPath != "" ? Path.GetFileName(_editorPath) : ""
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return false;
                return WriteEditorRecipe(dialog.FileName);
            }
        }

        private bool WriteEditorRecipe(string path)
        {
            try
            {
                DataSerializer.Serialization(_editorSteps, path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Can't save the recipe:\r\n\r\n" + ex.Message, EditorCaption,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            _editorPath = path;
            MarkEditorSaved();
            RecipeFileSaved(path);
            return true;
        }

        private bool ConfirmEditorDiscard(string action)
        {
            if (!IsEditorModified())
                return true;

            string name = _editorPath != "" ? "\"" + Path.GetFileName(_editorPath) + "\"" : "The new recipe";
            DialogResult answer = MessageBox.Show(this,
                name + " has unsaved changes.\r\n\r\nSave them before " + action + "?",
                EditorCaption, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button3);
            if (answer == DialogResult.Cancel)
                return false;
            if (answer == DialogResult.Yes)
                return SaveEditorRecipe();
            return true;
        }

        private void SaveEditorOnAppExit()
        {
            if (!(_editorMode || _editorParked) || !IsEditorModified())
                return;

            string name = _editorPath != "" ? "\"" + Path.GetFileName(_editorPath) + "\"" : "The new recipe";
            if (MessageBox.Show(this, name + " has unsaved changes.\r\n\r\nSave them before exiting?",
                    EditorCaption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                SaveEditorRecipe();
        }

        private void EditEditorSteps(Action edit)
        {
            string comments = _editorSteps.Count > 0 ? _editorSteps[0].StepComments : "";
            if (_editorSteps.Count > 0)
                _editorSteps[0].StepComments = "";
            edit();
            if (_editorSteps.Count > 0)
                _editorSteps[0].StepComments = comments;
        }

        private void InsertEditorStep(int offset)
        {
            List<int> selection = EditorSelection();
            if (selection.Count == 0)
                return;
            InsertEditorStepAt(offset == 0 ? selection[0] : selection[selection.Count - 1] + 1);
        }

        private void InsertEditorStepAt(int index)
        {
            if (_editorSteps.Count == 0)
                return;

            index = Math.Max(0, Math.Min(_editorSteps.Count, index));
            string name = index.ToString(CultureInfo.InvariantCulture) + " Step";
            StepItemData step;
            if (_edCopyOnInsert.Checked && _editorStep != null)
            {
                step = CloneEditorStep(_editorStep);
                step.StepName = name;
                StartFromEndValues(step);
            }
            else
                step = NewEditorStep(name);
            step.StepComments = "";
            EditEditorSteps(() => _editorSteps.Insert(index, step));

            FillEditorStepList(index);
            EditorChanged();
            _edStepName.Focus();
            _edStepName.SelectAll();
        }

        private void StartFromEndValues(StepItemData step)
        {
            for (int i = 0; i < _edGasInit.Length; i++)
            {
                StepItemData.MFCStruct gas = EditorGas(step, i);
                gas.InitialValue = gas.EndValue;
            }
            step.Chamber.InitialValue = step.Chamber.EndValue;
            step.MWPower.IncidentInitialValue = step.MWPower.IncidentEndValue;
        }

        private void InsertEditorSteps(int index, List<StepItemData> source)
        {
            if (source.Count == 0 || _editorSteps.Count == 0)
                return;

            index = Math.Max(0, Math.Min(_editorSteps.Count, index));
            List<StepItemData> copies = new List<StepItemData>();
            foreach (StepItemData step in source)
            {
                StepItemData copy = CloneEditorStep(step);
                copy.StepComments = "";
                copies.Add(copy);
            }
            EditEditorSteps(() => _editorSteps.InsertRange(index, copies));

            FillEditorStepList(index, copies.Count);
            EditorChanged();
        }

        private List<StepItemData> SelectedEditorSteps(List<int> selection)
        {
            List<StepItemData> steps = new List<StepItemData>();
            foreach (int index in selection)
                steps.Add(_editorSteps[index]);
            return steps;
        }

        private void DuplicateEditorSteps()
        {
            List<int> selection = EditorSelection();
            if (selection.Count == 0)
                return;
            InsertEditorSteps(selection[selection.Count - 1] + 1, SelectedEditorSteps(selection));
        }

        private void DeleteEditorStep()
        {
            List<int> selection = EditorSelection();
            if (selection.Count == 0 || selection.Count >= _editorSteps.Count)
                return;

            string question = selection.Count == 1
                ? "Delete step \"" + _editorSteps[selection[0]].StepName + "\"?"
                : "Delete " + selection.Count.ToString(CultureInfo.InvariantCulture) + " selected steps?";
            if (MessageBox.Show(this, question, EditorCaption,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            RemoveEditorSteps(selection);
        }

        private void RemoveEditorSteps(List<int> selection)
        {
            EditEditorSteps(() =>
            {
                for (int i = selection.Count - 1; i >= 0; i--)
                    _editorSteps.RemoveAt(selection[i]);
            });

            FillEditorStepList(Math.Min(selection[0], _editorSteps.Count - 1));
            EditorChanged();
        }

        private void CutEditorSteps()
        {
            List<int> selection = EditorSelection();
            if (selection.Count == 0 || selection.Count >= _editorSteps.Count)
                return;
            CopyEditorStep();
            RemoveEditorSteps(selection);
        }

        private bool CanMoveEditorSteps(List<int> selection, int mode)
        {
            if (selection.Count == 0 || selection.Count >= _editorSteps.Count)
                return false;
            int first = selection[0];
            int last = selection[selection.Count - 1];
            if (last - first != selection.Count - 1)
                return true;
            return mode < 0 ? first > 0 : last < _editorSteps.Count - 1;
        }

        private void MoveEditorStepBy(int delta)
        {
            MoveEditorSteps(delta < 0 ? -1 : 1);
        }

        private void MoveEditorSteps(int mode)
        {
            List<int> selection = EditorSelection();
            if (!CanMoveEditorSteps(selection, mode))
                return;

            int remaining = _editorSteps.Count - selection.Count;
            int start;
            if (mode == -2)
                start = 0;
            else if (mode == 2)
                start = remaining;
            else if (mode < 0)
                start = Math.Max(0, selection[0] - 1);
            else
                start = Math.Min(remaining, selection[0] + 1);

            List<StepItemData> moved = SelectedEditorSteps(selection);
            int shown = Math.Max(0, moved.IndexOf(_editorStep));
            EditEditorSteps(() =>
            {
                for (int i = selection.Count - 1; i >= 0; i--)
                    _editorSteps.RemoveAt(selection[i]);
                _editorSteps.InsertRange(start, moved);
            });

            List<int> selected = new List<int>();
            for (int i = 0; i < moved.Count; i++)
                selected.Add(start + i);
            FillEditorStepList(start + shown, selected);
            EditorChanged();
        }

        private void MoveEditorStep(int from, int slot)
        {
            int count = _editorSteps.Count;
            if (from < 0 || from >= count || slot < 0 || slot > count || slot == from || slot == from + 1)
                return;

            int to = slot > from ? slot - 1 : slot;
            EditEditorSteps(() =>
            {
                StepItemData moved = _editorSteps[from];
                _editorSteps.RemoveAt(from);
                _editorSteps.Insert(to, moved);
            });

            FillEditorStepList(to);
            EditorChanged();
        }

        private void CopyEditorStep()
        {
            List<int> selection = EditorSelection();
            if (selection.Count == 0)
                return;
            _editorClipboard = new List<StepItemData>();
            foreach (StepItemData step in SelectedEditorSteps(selection))
                _editorClipboard.Add(CloneEditorStep(step));
            SetEditorEnabled();
        }

        private void PasteEditorSteps(bool after)
        {
            if (_editorClipboard.Count == 0 || _editorSteps.Count == 0)
                return;

            List<int> selection = EditorSelection();
            int index;
            if (_editorMenuAtEnd || selection.Count == 0)
                index = _editorSteps.Count;
            else
                index = after ? selection[selection.Count - 1] + 1 : selection[0];
            InsertEditorSteps(index, _editorClipboard);
        }

        private void PasteEditorStep()
        {
            List<int> selection = EditorSelection();
            if (_editorClipboard.Count == 0 || selection.Count == 0)
                return;

            List<int> targets = new List<int>();
            if (_editorClipboard.Count == 1)
                targets.AddRange(selection);
            else
                for (int i = 0; i < _editorClipboard.Count && selection[0] + i < _editorSteps.Count; i++)
                    targets.Add(selection[0] + i);

            EditEditorSteps(() =>
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    int index = targets[i];
                    StepItemData pasted = CloneEditorStep(_editorClipboard[_editorClipboard.Count == 1 ? 0 : i]);
                    pasted.StepName = _editorSteps[index].StepName;
                    pasted.StepComments = "";
                    _editorSteps[index] = pasted;
                }
            });

            int show = targets.Contains(_editorIndex) ? _editorIndex : targets[0];
            FillEditorStepList(show, targets);
            EditorChanged();
        }

        private void RenameEditorStep()
        {
            if (_editorStep == null)
                return;
            _edStepName.Focus();
            _edStepName.SelectAll();
        }

        private void SelectAllEditorSteps()
        {
            if (_editorSteps.Count == 0)
                return;
            _editorSelecting = true;
            try
            {
                _edStepList.BeginUpdate();
                for (int i = 0; i < _edStepList.Items.Count; i++)
                    _edStepList.SetSelected(i, true);
                _edStepList.EndUpdate();
            }
            finally
            {
                _editorSelecting = false;
            }
            SetEditorEnabled();
        }

        private ContextMenuStrip BuildEditorStepMenu()
        {
            _edStepMenu = new ContextMenuStrip
            {
                Font = EditorListFont,
                ImageScalingSize = new Size(20, 20)
            };

            _edMenuDuplicate = EditorStepMenuItem("Duplicate", '\uE710', "Ctrl+D", DuplicateEditorSteps);
            _edMenuCopy = EditorStepMenuItem("Copy", '\uE8C8', "Ctrl+C", CopyEditorStep);
            _edMenuPasteAfter = EditorStepMenuItem("Paste", '\uE77F', "Ctrl+V", () => PasteEditorSteps(true));
            _edMenuPasteValues = EditorStepMenuItem("Paste Values", '\uE77F', "Ctrl+Shift+V", PasteEditorStep);
            _edMenuTop = EditorStepMenuItem("Move to Top", '\uE70E', "", () => MoveEditorSteps(-2));
            _edMenuBottom = EditorStepMenuItem("Move to Bottom", '\uE70D', "", () => MoveEditorSteps(2));
            _edMenuDelete = EditorStepMenuItem("Delete", '\uE74D', "Del", DeleteEditorStep);

            _edStepMenu.Items.AddRange(new ToolStripItem[]
            {
                _edMenuDuplicate, _edMenuCopy, _edMenuPasteAfter, _edMenuPasteValues, new ToolStripSeparator(),
                _edMenuTop, _edMenuBottom, new ToolStripSeparator(),
                _edMenuDelete
            });
            _edStepMenu.Opening += EditorStepMenu_Opening;
            _edStepMenu.Closed += (s, e) => BeginInvoke((Action)(() => _editorMenuAtEnd = false));
            return _edStepMenu;
        }

        private ToolStripMenuItem EditorStepMenuItem(string text, char glyph, string keys, Action click)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text) { ShortcutKeyDisplayString = keys };
            if (glyph != '\0')
                Theme.Glyph(item, glyph, 20);
            item.Click += (s, e) =>
            {
                if (_editorMode)
                    click();
            };
            return item;
        }

        private void EditorStepMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            int count = _editorSteps.Count;
            if (!_editorMode || count == 0)
            {
                e.Cancel = true;
                return;
            }

            List<int> selection = EditorSelection();
            bool has = selection.Count > 0 && _editorStep != null;
            bool many = selection.Count > 1;
            bool clip = _editorClipboard.Count > 0;
            string steps = many ? selection.Count.ToString(CultureInfo.InvariantCulture) + " Steps" : "Step";
            string clipped = _editorClipboard.Count > 1
                ? " (" + _editorClipboard.Count.ToString(CultureInfo.InvariantCulture) + " Steps)" : "";

            _edMenuDuplicate.Text = "Duplicate " + steps;
            _edMenuDuplicate.Enabled = has;
            _edMenuCopy.Text = "Copy " + steps;
            _edMenuCopy.Enabled = has;
            _edMenuPasteAfter.Text = "Paste" + clipped;
            _edMenuPasteAfter.Enabled = clip;
            _edMenuPasteValues.Enabled = has && clip;
            _edMenuTop.Enabled = has && CanMoveEditorSteps(selection, -1);
            _edMenuBottom.Enabled = has && CanMoveEditorSteps(selection, 1);
            _edMenuDelete.Text = "Delete " + steps;
            _edMenuDelete.Enabled = has && selection.Count < count;
        }

        private void EditorStepList_KeyDown(object sender, KeyEventArgs e)
        {
            Action action = null;
            switch (e.KeyData)
            {
                case Keys.Control | Keys.C: action = CopyEditorStep; break;
                case Keys.Control | Keys.X: action = CutEditorSteps; break;
                case Keys.Control | Keys.V: action = () => PasteEditorSteps(true); break;
                case Keys.Control | Keys.Shift | Keys.V: action = PasteEditorStep; break;
                case Keys.Control | Keys.D: action = DuplicateEditorSteps; break;
                case Keys.Control | Keys.A: action = SelectAllEditorSteps; break;
                case Keys.Delete: action = DeleteEditorStep; break;
                case Keys.Insert: action = () => InsertEditorStep(1); break;
                case Keys.F2: action = RenameEditorStep; break;
                case Keys.Alt | Keys.Up: action = () => MoveEditorSteps(-1); break;
                case Keys.Alt | Keys.Down: action = () => MoveEditorSteps(1); break;
            }
            if (action == null || !_editorMode)
                return;
            e.Handled = true;
            e.SuppressKeyPress = true;
            _editorMenuAtEnd = false;
            action();
        }

        private static string FormatEditorSpan(TimeSpan span)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}",
                (int)span.TotalHours, span.Minutes, span.Seconds);
        }

        private void EditorStepList_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _editorSteps.Count)
                return;

            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color back = selected ? Theme.Current.Accent : _edStepList.BackColor;
            Color fore = selected ? Theme.Current.AccentText : _edStepList.ForeColor;
            Color muted = Color.FromArgb(
                (fore.R * 3 + back.R * 2) / 5, (fore.G * 3 + back.G * 2) / 5, (fore.B * 3 + back.B * 2) / 5);

            using (SolidBrush brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);

            StepItemData step = _editorSteps[e.Index];
            Font font = _edStepList.Font;
            Rectangle area = Rectangle.Inflate(e.Bounds, -4, 0);
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

            string number = (e.Index + 1).ToString(CultureInfo.InvariantCulture);
            int numberWidth = TextRenderer.MeasureText("000", font, Size.Empty, flags).Width;
            TextRenderer.DrawText(e.Graphics, number, font,
                new Rectangle(area.X, area.Y, numberWidth, area.Height), muted, flags | TextFormatFlags.Right);

            string time = FormatEditorSpan(step.StepDuration);
            int timeWidth = TextRenderer.MeasureText(time, font, Size.Empty, flags).Width;
            TextRenderer.DrawText(e.Graphics, time, font, area, muted, flags | TextFormatFlags.Right);

            int nameLeft = area.X + numberWidth + 6;
            Rectangle name = new Rectangle(nameLeft, area.Y, Math.Max(0, area.Right - timeWidth - 6 - nameLeft), area.Height);
            TextRenderer.DrawText(e.Graphics, step.StepName ?? "", font, name, fore, flags | TextFormatFlags.EndEllipsis);
        }

        private void EditorStepList_MouseDown(object sender, MouseEventArgs e)
        {
            _editorDragIndex = -1;
            int index = _edStepList.IndexFromPoint(e.Location);
            if (index >= _edStepList.Items.Count || (index >= 0 && !_edStepList.GetItemRectangle(index).Contains(e.Location)))
                index = -1;

            if (e.Button == MouseButtons.Right)
            {
                _editorMenuAtEnd = index < 0;
                if (index >= 0 && !_edStepList.GetSelected(index))
                {
                    _editorSelecting = true;
                    try
                    {
                        _edStepList.ClearSelected();
                        _edStepList.SetSelected(index, true);
                    }
                    finally
                    {
                        _editorSelecting = false;
                    }
                    ShowEditorStep(index);
                }
                return;
            }

            if (e.Button != MouseButtons.Left || index < 0 || Control.ModifierKeys != Keys.None)
                return;
            _editorDragIndex = index;
            Size size = SystemInformation.DragSize;
            _editorDragBox = new Rectangle(e.X - size.Width / 2, e.Y - size.Height / 2, size.Width, size.Height);
        }

        private void EditorStepList_MouseMove(object sender, MouseEventArgs e)
        {
            if (_editorDragIndex < 0 || (e.Button & MouseButtons.Left) == 0 || _editorDragBox.Contains(e.Location))
                return;
            int from = _editorDragIndex;
            _editorDragIndex = -1;
            if (_edStepList.Items.Count < 2)
                return;
            _editorDropSlot = -1;
            _edStepList.DoDragDrop(from, DragDropEffects.Move);
            ClearEditorDropMarker();
        }

        private void EditorStepList_DragOver(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(int)))
            {
                e.Effect = DragDropEffects.None;
                return;
            }
            e.Effect = DragDropEffects.Move;

            Point p = _edStepList.PointToClient(new Point(e.X, e.Y));
            int itemHeight = _edStepList.ItemHeight;
            int topIndex = _edStepList.TopIndex;
            if (p.Y < itemHeight / 2 && _edStepList.TopIndex > 0)
                _edStepList.TopIndex--;
            else if (p.Y > _edStepList.ClientSize.Height - itemHeight / 2)
                _edStepList.TopIndex++;

            int slot = EditorDropSlot(p);
            if (slot != _editorDropSlot || topIndex != _edStepList.TopIndex)
            {
                _editorDropSlot = slot;
                _edStepList.Refresh();
            }
            DrawEditorDropMarker();
        }

        private void EditorStepList_DragDrop(object sender, DragEventArgs e)
        {
            int slot = EditorDropSlot(_edStepList.PointToClient(new Point(e.X, e.Y)));
            ClearEditorDropMarker();
            if (!e.Data.GetDataPresent(typeof(int)))
                return;
            MoveEditorStep((int)e.Data.GetData(typeof(int)), slot);
        }

        private int EditorDropSlot(Point p)
        {
            int count = _edStepList.Items.Count;
            if (count == 0)
                return 0;
            int index = _edStepList.IndexFromPoint(p);
            if (index < 0 || index >= count)
                return count;
            Rectangle r = _edStepList.GetItemRectangle(index);
            return p.Y < r.Top + r.Height / 2 ? index : index + 1;
        }

        private void DrawEditorDropMarker()
        {
            if (_editorDropSlot < 0)
                return;
            int count = _edStepList.Items.Count;
            int y = _editorDropSlot < count
                ? _edStepList.GetItemRectangle(_editorDropSlot).Top
                : _edStepList.GetItemRectangle(count - 1).Bottom - 1;
            if (y < 0 || y > _edStepList.ClientSize.Height)
                return;
            using (Graphics g = _edStepList.CreateGraphics())
            using (Pen pen = new Pen(_edStepList.ForeColor, 2))
                g.DrawLine(pen, 0, y, _edStepList.ClientSize.Width, y);
        }

        private void ClearEditorDropMarker()
        {
            if (_editorDropSlot < 0)
                return;
            _editorDropSlot = -1;
            _edStepList.Invalidate();
        }
    }
}
