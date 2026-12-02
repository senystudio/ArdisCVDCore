using System;
using System.Globalization;
using System.Windows.Forms;

namespace ArdisCVDCore
{
    public class TimeSpinner : NumericUpDown
    {
        private const int WheelNotch = 120;

        private int _wheelRest;

        public TimeSpinner()
        {
            DecimalPlaces = 0;
            Increment = 1;
            TextAlign = HorizontalAlignment.Center;
        }

        public TimeSpinner CarryTo { get; set; }

        public override void UpButton()
        {
            CommitTyped();
            StepUp();
        }

        public override void DownButton()
        {
            CommitTyped();
            StepDown();
        }

        protected override void UpdateEditText()
        {
            Text = ((int)Value).ToString("00", CultureInfo.InvariantCulture);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            HandledMouseEventArgs handled = e as HandledMouseEventArgs;
            if (handled != null)
                handled.Handled = true;

            CommitTyped();
            _wheelRest += e.Delta;
            while (_wheelRest >= WheelNotch)
            {
                _wheelRest -= WheelNotch;
                StepUp();
            }
            while (_wheelRest <= -WheelNotch)
            {
                _wheelRest += WheelNotch;
                StepDown();
            }
        }

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            BeginInvoke(new MethodInvoker(() => Select(0, Text.Length)));
        }

        private void CommitTyped()
        {
            if (UserEdit)
                ValidateEditText();
        }

        private bool StepUp()
        {
            if (Value + 1 <= Maximum)
            {
                Value += 1;
                return true;
            }
            if (CarryTo != null && CarryTo.StepUp())
            {
                Value = Minimum;
                return true;
            }
            return false;
        }

        private bool StepDown()
        {
            if (Value - 1 >= Minimum)
            {
                Value -= 1;
                return true;
            }
            if (CarryTo != null && CarryTo.StepDown())
            {
                Value = Maximum;
                return true;
            }
            return false;
        }
    }
}
