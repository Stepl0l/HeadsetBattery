using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: AssemblyVersion("0.0.0.0")]
internal static class Headset
{
	public class Reading
	{
		public int Level = -1;

		public string Error;

		public int Percent
		{
			get
			{
				return (Level < 0) ? (-1) : (Level * 100 / 4);
			}
		}
	}

	private const string DeviceMatch = "vid_1038&pid_1290&mi_00";

	private const byte CmdStatus = 65;

	private const byte CmdBattery = 64;

	private const byte StatusOff = 2;

	private const byte StatusOn = 4;

	public const int MaxLevel = 4;

	private const int TimeoutMs = 1500;

	public static bool Debug;

	public static Reading Read()
	{
		Reading reading = new Reading();
		string text = Hid.FindPath("vid_1038&pid_1290&mi_00");
		if (text == null)
		{
			reading.Error = "base station not found";
			return reading;
		}
		using (SafeFileHandle safeFileHandle = Hid.Open(text))
		{
			if (safeFileHandle.IsInvalid)
			{
				reading.Error = "can't open base station";
				return reading;
			}
			int input;
			int output;
			if (!Hid.ReportLengths(safeFileHandle, out input, out output) || input < 2 || output < 3)
			{
				reading.Error = "unexpected base station reply";
				return reading;
			}
			using (FileStream f = new FileStream(safeFileHandle, FileAccess.ReadWrite, 1, true))
			{
				int num = Query(f, 65, input, output);
				if (num < 0)
				{
					reading.Error = "no answer from base station";
					return reading;
				}
				switch (num)
				{
				case 2:
					reading.Error = "headset off";
					return reading;
				default:
					reading.Error = "not connected (status " + num + ")";
					return reading;
				case 4:
				{
					int num2 = Query(f, 64, input, output);
					if (num2 < 0)
						reading.Error = "no answer from base station";
					else if (num2 > 4)
					{
						reading.Error = "unexpected battery value " + num2;
					}
					else
					{
						reading.Level = num2;
					}
					break;
				}
				}
			}
		}
		return reading;
	}

	private static int Query(FileStream f, byte cmd, int inLen, int outLen)
	{
		byte[] array = new byte[outLen];
		array[1] = cmd;
		array[2] = 170;
		byte[] array2 = new byte[inLen];
		IAsyncResult asyncResult = f.BeginRead(array2, 0, array2.Length, null, null);
		IAsyncResult asyncResult2 = f.BeginWrite(array, 0, array.Length, null, null);
		if (!asyncResult2.AsyncWaitHandle.WaitOne(1500))
			return -1;
		f.EndWrite(asyncResult2);
		if (!asyncResult.AsyncWaitHandle.WaitOne(1500))
			return -1;
		int num = f.EndRead(asyncResult);
		if (Debug)
			Console.WriteLine("cmd {0:X2} -> {1}", cmd, BitConverter.ToString(array2, 0, Math.Min(num, 8)));
		return (num >= 2) ? array2[1] : (-1);
	}
}
internal static class Hid
{
	private struct SP_DEVICE_INTERFACE_DATA
	{
		public int cbSize;

		public Guid cls;

		public int flags;

		public IntPtr reserved;
	}

	[DllImport("hid.dll")]
	private static extern void HidD_GetHidGuid(out Guid g);

	[DllImport("hid.dll")]
	private static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr data);

	[DllImport("hid.dll")]
	private static extern bool HidD_FreePreparsedData(IntPtr data);

	[DllImport("hid.dll")]
	private static extern int HidP_GetCaps(IntPtr data, [Out] ushort[] caps);

	[DllImport("setupapi.dll", CharSet = CharSet.Auto)]
	private static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr hwnd, int flags);

	[DllImport("setupapi.dll", SetLastError = true)]
	private static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid g, int idx, ref SP_DEVICE_INTERFACE_DATA d);

	[DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
	private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA d, IntPtr detail, int size, out int req, IntPtr info);

	[DllImport("setupapi.dll")]
	private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

	[DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
	private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr tmpl);

	public static string FindPath(string match)
	{
		Guid g;
		HidD_GetHidGuid(out g);
		IntPtr set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 18);
		try
		{
			SP_DEVICE_INTERFACE_DATA d = default(SP_DEVICE_INTERFACE_DATA);
			d.cbSize = Marshal.SizeOf(d);
			for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d); i++)
			{
				int req;
				SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out req, IntPtr.Zero);
				if (req <= 0)
					continue;
				IntPtr intPtr = Marshal.AllocHGlobal(req);
				try
				{
					Marshal.WriteInt32(intPtr, (IntPtr.Size == 8) ? 8 : 6);
					if (SetupDiGetDeviceInterfaceDetail(set, ref d, intPtr, req, out req, IntPtr.Zero))
					{
						string text = Marshal.PtrToStringAuto(new IntPtr(intPtr.ToInt64() + 4));
						if (text.ToLowerInvariant().Contains(match))
							return text;
					}
				}
				finally
				{
					Marshal.FreeHGlobal(intPtr);
				}
			}
		}
		finally
		{
			SetupDiDestroyDeviceInfoList(set);
		}
		return null;
	}

	public static SafeFileHandle Open(string path)
	{
		return CreateFile(path, 3221225472u, 3u, IntPtr.Zero, 3u, 1073741824u, IntPtr.Zero);
	}

	public static bool ReportLengths(SafeFileHandle h, out int input, out int output)
	{
		input = (output = 0);
		IntPtr data;
		if (!HidD_GetPreparsedData(h, out data))
			return false;
		try
		{
			ushort[] array = new ushort[32];
			HidP_GetCaps(data, array);
			input = array[2];
			output = array[3];
			return true;
		}
		finally
		{
			HidD_FreePreparsedData(data);
		}
	}
}
internal class TrayApp : ApplicationContext
{
	private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string AppName = "HeadsetBattery";

	private const string DeviceName = "Arctis Pro Wireless";

	private const int LowLevel = 1;

	private const int NormalMs = 600000;

	private const int RetryMs = 30000;

	private DateTime lastCheck = DateTime.MinValue;

	private NotifyIcon tray = new NotifyIcon();

	private Control ui = new Control();

	private System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

	private ToolStripMenuItem startup;

	private Icon currentIcon;

	private int warnedAt = int.MaxValue;

	private bool busy;

	public TrayApp()
	{
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
		ToolStripItemCollection items = contextMenuStrip.Items;
		EventHandler onClick = delegate
		{
			Refresh();
		};
		items.Add("Refresh now", null, onClick);
		startup = new ToolStripMenuItem("Start with Windows", null, delegate
		{
			ToggleStartup();
		});
		startup.Checked = IsStartup();
		contextMenuStrip.Items.Add(startup);
		contextMenuStrip.Items.Add(new ToolStripSeparator());
		contextMenuStrip.Items.Add("Exit", null, delegate
		{
			tray.Visible = false;
			Application.Exit();
		});
		tray.ContextMenuStrip = contextMenuStrip;
		tray.MouseClick += delegate(object s, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
				Refresh();
		};
		tray.MouseMove += delegate
		{
			if ((DateTime.Now - lastCheck).TotalSeconds >= 30.0)
				Refresh();
		};
		tray.Text = "Headset battery: checking...";
		ui.CreateControl();
		IntPtr handle = ui.Handle;
		SetIcon(-1);
		tray.Visible = true;
		timer.Interval = 600000;
		timer.Tick += delegate
		{
			Refresh();
		};
		timer.Start();
		Refresh();
	}

	private void Refresh()
	{
		if (busy)
			return;
		busy = true;
		lastCheck = DateTime.Now;
		ThreadPool.QueueUserWorkItem(delegate
		{
			Headset.Reading r;
			try
			{
				r = Headset.Read();
			}
			catch (Exception ex)
			{
				r = new Headset.Reading();
				r.Error = ex.Message;
			}
			try
			{
				ui.BeginInvoke((MethodInvoker)delegate
				{
					Show(r);
					busy = false;
				});
			}
			catch
			{
				busy = false;
			}
		});
	}

	private void Show(Headset.Reading r)
	{
		SetIcon(r.Level);
		timer.Interval = ((r.Level < 0) ? 30000 : 600000);
		string text = "Arctis Pro Wireless: " + ((r.Level < 0) ? r.Error : (r.Percent + "%"));
		tray.Text = ((text.Length > 63) ? text.Substring(0, 63) : text);
		if (r.Level >= 0)
		{
			if (r.Level > 1)
				warnedAt = int.MaxValue;
			else if (r.Level < warnedAt)
			{
				warnedAt = r.Level;
				tray.ShowBalloonTip(5000, "Headset battery low", (r.Level == 0) ? "The headset is almost empty. Swap the battery now." : ("The headset is at about " + r.Percent + "%."), ToolTipIcon.Warning);
			}
		}
	}

	private static Color LevelColor(int level)
	{
		if (level < 0)
			return Color.FromArgb(150, 150, 150);
		if (level >= 3)
			return Color.FromArgb(90, 220, 90);
		if (level == 2)
			return Color.FromArgb(255, 200, 40);
		return Color.FromArgb(255, 70, 70);
	}

	private static Bitmap DrawIcon(int level)
	{
		Bitmap bitmap = new Bitmap(32, 32);
		using (Graphics graphics = Graphics.FromImage(bitmap))
		{
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			graphics.Clear(Color.Transparent);
			Color color = LevelColor(level);
			float num = ((level < 0) ? 3 : 0);
			using (Pen pen = new Pen(color, 3.4f))
				using (Brush brush = new SolidBrush(color))
				{
					graphics.DrawArc(pen, 5f, 2f + num, 22f, 24f, 180f, 180f);
					graphics.FillRectangle(brush, 2f, 13f + num, 8f, 11f);
					graphics.FillRectangle(brush, 22f, 13f + num, 8f, 11f);
				}
			if (level >= 0)
			{
				graphics.SmoothingMode = SmoothingMode.None;
				using (Brush brush2 = new SolidBrush(color))
					using (Brush brush3 = new SolidBrush(Color.FromArgb(90, 90, 90)))
					{
						for (int i = 0; i < 4; i++)
						{
							graphics.FillRectangle((i < level) ? brush2 : brush3, 1 + i * 8, 27, 6, 5);
						}
					}
			}
		}
		return bitmap;
	}

	private void SetIcon(int level)
	{
		using (Bitmap bitmap = DrawIcon(level))
		{
			IntPtr hicon = bitmap.GetHicon();
			Icon icon = currentIcon;
			currentIcon = (Icon)Icon.FromHandle(hicon).Clone();
			DestroyIcon(hicon);
			tray.Icon = currentIcon;
			if (icon != null)
				icon.Dispose();
		}
	}

	[DllImport("user32.dll")]
	private static extern bool DestroyIcon(IntPtr h);

	private bool IsStartup()
	{
		using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run"))
			return registryKey != null && registryKey.GetValue("HeadsetBattery") != null;
	}

	private void ToggleStartup()
	{
		using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
		{
			if (IsStartup())
				registryKey.DeleteValue("HeadsetBattery", false);
			else
				registryKey.SetValue("HeadsetBattery", "\"" + Application.ExecutablePath + "\"");
		}
		startup.Checked = IsStartup();
	}

	[STAThread]
	private static void Main(string[] args)
	{
		if (args.Length > 0 && args[0] == "--test")
		{
			Headset.Debug = true;
			Headset.Reading reading = Headset.Read();
			Console.WriteLine("Arctis Pro Wireless: " + ((reading.Level < 0) ? ("no reading, " + reading.Error) : (reading.Percent + "%")));
			return;
		}
		if (args.Length > 1 && args[0] == "--icons")
		{
			using (Bitmap bitmap = new Bitmap(864, 192))
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					graphics.Clear(Color.FromArgb(32, 32, 32));
					graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
					for (int i = -1; i <= 4; i++)
					{
						using (Bitmap bitmap2 = DrawIcon(i))
							using (Bitmap image = new Bitmap(bitmap2, 16, 16))
							{
								int num = (i + 1) * 144 + 8;
								graphics.DrawImage(bitmap2, num, 8, 128, 128);
								graphics.DrawImage(image, num + 56, 156, 16, 16);
							}
					}
					bitmap.Save(args[1], ImageFormat.Png);
					return;
				}
		}
		bool createdNew;
		using (new Mutex(true, "HeadsetBatteryTray", out createdNew))
		{
			if (createdNew)
			{
				Application.EnableVisualStyles();
				Application.Run(new TrayApp());
			}
		}
	}
}
