using Microsoft.Win32;

using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

using UDC;

namespace Kesco.Lib.Win.Document.Checkers
{
	public enum ProfileType
	{
		TiffProfile,
		PDFProfile
	}

	public class TestPrinter
	{
		private const string PDFProfile = "Document to PDF, Color, Multipage";
		private const string TiffProfile = "Document to TIFF, Black&White, Multipage";

		private const string WripperGuid = "E81766E2-8035-4BC4-97DA-A4A4E584DBC9";
		private const string PrinterGuid = "D5970830-0EF6-43CC-886E-D3D249D6D519";

		private static IUDC objUDC = null;

		private static Type GetObjPrntType(string CLSID)
		{
			var clsidValue64 = Microsoft.Win32.Registry.GetValue(
				$"HKEY_CLASSES_ROOT\\CLSID\\{{{CLSID}}}",
				"",
				null);

			var clsidValue32 = Microsoft.Win32.Registry.GetValue(
				$"HKEY_CLASSES_ROOT\\WOW6432Node\\CLSID\\{{{CLSID}}}",
				"",
				null);

			var clsidExists = !(clsidValue64 is null && clsidValue32 is null);

			Type objPrnType = null;

			if (clsidExists)
			{
				objPrnType = Type.GetTypeFromCLSID(new Guid(WripperGuid));
			}

			return objPrnType;
		}

		public static bool CheckPrinterExists()
		{
			if (!(objUDC is null))
			{
				Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: CheckPrinterExists, printer is found");
				return true;
			}

			object objPrn = null;
			
			try
			{
				bool v6 = true;
				var objPrnType = GetObjPrntType(WripperGuid);

				if (objPrnType is null)
				{
					objPrnType = GetObjPrntType(PrinterGuid);
					v6 = false;
				}

				if (objPrnType is null)
				{
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: CheckPrinterExists, printer is NOT found");
					return false;
				}
				else
				{
					Thread.Sleep(1000);
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: CheckPrinterExists, going to create printer");
					objPrn = Activator.CreateInstance(objPrnType);
					objPrnType = null;

					if (objPrn is null)
					{
						Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: CheckPrinterExists, printer is NOT found");
						return false;
					}
					else if (v6)
					{
						objUDC = (IUDC)objPrn;
						objPrn = null;
					}
					else
					{
						Marshal.ReleaseComObject(objPrn);
						objPrn = null;
					}

					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: CheckPrinterExists, printer is created");
					return true;
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: CheckPrinterExists, printer is NOT found");
				Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: CheckPrinterExists, ex :{ex}");
				return false;
			}
			finally
			{
				if (!(objPrn is null))
				{
					Marshal.ReleaseComObject(objPrn);
					//objPrn = null;
				}
			}
		}

		public static string GetPrinterPath()
		{
			Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath printer com exists : {!(objUDC is null)}");
			object objPrn = null;
			object objPrf = null;

			if (objUDC is null || objUDC.Version < 6)
			{
				//Type objPrnType = Type.GetTypeFromCLSID(new Guid(WripperGuid));
				Type objPrnType = GetObjPrntType(WripperGuid);

				if (objPrnType is null)
				{
					//objPrnType = Type.GetTypeFromCLSID(new Guid(PrinterGuid));
					objPrnType = GetObjPrntType(PrinterGuid);
				}

				if (objPrnType is null)
				{
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, printer is NOT found");
					return null;
				}

				try
				{
					Thread.Sleep(1000);
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, going to create printer");
					objPrn = Activator.CreateInstance(objPrnType);

					if (objPrn is null)
					{
						Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, printer is NOT found");
						return null;
					}

					var ver = RunCom.GetProperty(objPrn, "Version");
					int v = 0;

					if (ver is float)
						v = (int)(float)ver;
					else
						v = (int)ver;
					
					if (v < 6)
					{
						var str = (string)RunCom.GetProperty(objPrn, "DefaultProfile");
						objPrf = RunCom.GetProperty(objPrn, "Profile", str);
						var path = (string)RunCom.GetProperty(objPrf, "PreDefinedImageFilePath");
						
						if (!string.IsNullOrEmpty(path))
							return path;
					}
					else
					{
						objUDC = (IUDC)objPrn;
						objPrf = RunCom.GetProperty(objPrn, "Printers", DocumentEnvironment.PrinterName);
						objPrn = null;

						if (objPrf is null)
						{
							Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, printer is NOT found");
							return null;
						}

						object Profile = RunCom.GetProperty(objPrf, "Profile");

						if (Profile is null)
						{
							Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, printer is NOT found");
							return null;
						}

						object OutputLocation = RunCom.GetProperty(Profile, "OutputLocation");
						Marshal.ReleaseComObject(Profile);
						Profile = null;

						if (OutputLocation is null)
						{
							Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, printer is NOT found");
							return null;
						}

						var s = RunCom.GetProperty(OutputLocation, "FolderPath");

						string path = s as string;
						Marshal.ReleaseComObject(OutputLocation);
						OutputLocation = null;

						if (string.IsNullOrEmpty(path))
						{
							Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, printer is NOT found");
							return null;
						}
						else
						{
							path = Path.GetFullPath(
								path.Replace(
									"&[TEMP]",
									Path.GetTempPath()).Replace("&[Documents]",
									System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments)));
						}

						return path;
					}
				}
				catch (Exception ex)
				{
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, printer is NOT found");
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, exception:{ex}");
					Data.Env.WriteToLog(ex, "TestPrinter.GetPrinterPath");
				}
				finally
				{
					//objPrnType = null;

					if (!(objPrn is null))
					{
						Marshal.ReleaseComObject(objPrn);
						//objPrn = null;
					}
					if (!(objPrf is null))
					{
						Marshal.ReleaseComObject(objPrf);
						//objPrf = null;
					}
				}
			}
			else
			{
				try
				{
					Printer pr = objUDC.Printers[DocumentEnvironment.PrinterName];
					string path = pr.Profile.OutputLocation.FolderPath;
					Marshal.ReleaseComObject(pr);
					pr = null;

					if (string.IsNullOrEmpty(path))
					{
						Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, printer is NOT found");
						return null;
					}
					else
					{
						path = Path.GetFullPath(
							path.Replace(
								"&[TEMP]",
								Path.GetTempPath()).Replace("&[Documents]",
								System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments)));
					}

					return path;
				}
				catch (Exception ex)
				{
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, printer is NOT found");
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterPath, exception:{ex}");
					Log.Logger.WriteEx(ex);
				}
			}

			return null;
		}

		/// <summary>
		/// Установить профиль принтера
		/// Этот метод может вызвать ошибку RPC_E_CANTCALLOUT_ININPUTSYNCCALL если вызвается WndProc
		/// </summary>
		/// <param name="profile"></param>
		public static void SetPrinterProfile(ProfileType profile)
		{
			Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: SetPrinterProfile printer com exists : {!(objUDC is null)}");

			if (!(objUDC is null))
			{
				Printer pr = objUDC.Printers[DocumentEnvironment.PrinterName];

				pr.Profile.PageSetup.ResolutionX = 200;
				pr.Profile.PageSetup.ResolutionY = 200;
				pr.Profile.OutputLocation.FolderPath = "&[TEMP]\\Documents";
				pr.Profile.OutputLocation.FileName = "&[DocName(0)].&[ImageType]";
				pr.Profile.OutputLocation.Mode = LocationModeID.LM_PREDEFINED;
				pr.Profile.OutputLocation.OverwriteExistingFile = true;
				pr.Profile.PageSetup.Units = UnitID.UNIT_IN;
				pr.Profile.Advanced.ShowNotifications = false;
				pr.Profile.Advanced.ShowProgressWnd = false;
				
				if (
					pr.Profile.FileFormat.TIFF.ColorSpace == ColorSpaceID.CS_TRUECOLOR || 
					pr.Profile.FileFormat.TIFF.ColorSpace == ColorSpaceID.CS_COLOR_256)
				{
					pr.Profile.FileFormat.TIFF.ColorSpace = ColorSpaceID.CS_TRUECOLOR;
					pr.Profile.FileFormat.TIFF.Compression = CompressionID.CMP_FLATE;
				}
				else
				{
					pr.Profile.FileFormat.TIFF.ColorSpace = ColorSpaceID.CS_BLACKWHITE;
					pr.Profile.FileFormat.TIFF.Compression = CompressionID.CMP_CCITTGR4;
				}

				if (
					pr.Profile.FileFormat.PDF.ColorSpace == ColorSpaceID.CS_TRUECOLOR || 
					pr.Profile.FileFormat.PDF.ColorSpace == ColorSpaceID.CS_COLOR_256)
				{
					pr.Profile.FileFormat.PDF.ColorSpace = ColorSpaceID.CS_TRUECOLOR;
					pr.Profile.FileFormat.PDF.Compression = CompressionID.CMP_FLATE;
				}
				else
				{
					pr.Profile.FileFormat.PDF.ColorSpace = ColorSpaceID.CS_BLACKWHITE;
					pr.Profile.FileFormat.PDF.Compression = CompressionID.CMP_CCITTGR4;
				}

				pr.Profile.FileFormat.ActualFormat = 
					profile == ProfileType.PDFProfile ? 
					FormatID.FMT_PDF : 
					FormatID.FMT_TIFF;

				pr.Profile.PostProcessing.Mode = PostProcessingModeID.PP_OPEN_CUSTOM_APP;
				pr.Profile.PostProcessing.CustomAppPath = System.Windows.Forms.Application.ExecutablePath;

				pr.Profile.PostProcessing.CustomAppParameters = "\"&[OutFile(0)]\"";
				Marshal.ReleaseComObject(pr);
				
				//pr = null;
				return;
			}

			//Type objPrnType = Type.GetTypeFromCLSID(new Guid(PrinterGuid));
			Type objPrnType = GetObjPrntType(PrinterGuid);

			if (objPrnType is null)
			{
				Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: SetPrinterProfile, printer is NOT found");
				return;
			}

			if (!objPrnType.HasElementType)
			{
				Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: SetPrinterProfile, printer is NOT found");
				return;
			}

			object objPrn = null;
			object objPrf = null;

			try
			{
				Thread.Sleep(1000);
				Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: SetPrinterProfile, going to create printer");
				objPrn = Activator.CreateInstance(objPrnType);

				if (objPrn is null)
				{
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: SetPrinterProfile, printer is NOT found");
					return;
				}

				if (string.IsNullOrEmpty(DocumentEnvironment.PrinterName))
				{
					Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: SetPrinterProfile, printer is NOT found");
					return;
				}

				RunCom.SetProperty(objPrn, "PrinterName", DocumentEnvironment.PrinterName);
				var str = (string)RunCom.GetProperty(objPrn, "DefaultProfile");
				string profStr = profile == ProfileType.TiffProfile ? TiffProfile : PDFProfile;

				if (str != profStr)
				{
					objPrf = RunCom.GetProperty(objPrn, "Profile", profStr);

					if (!(objPrn is null))
					{
						Marshal.ReleaseComObject(objPrn);
						objPrn = null;
					}

					if (!(objPrf is null))
					{
						RunCom.SetProperty(objPrf, "Default", 0);
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: SetPrinterProfile, printer is NOT found");
				Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: SetPrinterProfile, exeption:{ex}");
			}
			finally
			{
				//if (objPrnType != null)
				//	objPrnType = null;

				if (!(objPrn is null))
				{
					Marshal.ReleaseComObject(objPrn);
					//objPrn = null;
				}

				if (!(objPrf is null))
				{
					Marshal.ReleaseComObject(objPrf);
					//objPrf = null;
				}
			}

			DocumentEnvironment.PrinterPath = null;
		}

		/// <summary>
		/// Установить профиль принтера
		/// Этот метод безопасен для вызова из WndProc
		/// 
		/// </summary>
		/// <param name="profile"></param>
		public static void SetPrinterProfileAsync(ProfileType profile)
		{
			var thread = new Thread(() => { SetPrinterProfile(profile); })
			{
				IsBackground = true
			};

			thread.Start();
			thread.Join();
		}

		/// <summary>
		/// Проверка профиля принтера
		/// Этот метод может вызвать ошибку RPC_E_CANTCALLOUT_ININPUTSYNCCALL если вызвается WndProc
		/// </summary>
		/// <returns></returns>
		public static bool CheckPrinterProfile()
		{
			Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: CheckPrinterProfile printer com exists : {!(objUDC is null)}");

			if (objUDC is null)
			{
				return true;
			}

			try
			{
				Printer pr = objUDC.Printers[DocumentEnvironment.PrinterName];

				bool ret = 
					pr.Profile.PageSetup.ResolutionX <= 204 && 
					pr.Profile.PageSetup.ResolutionY <= 200 &&
					pr.Profile.OutputLocation.Mode == LocationModeID.LM_PREDEFINED &&
					pr.Profile.OutputLocation.FolderPath == "&[TEMP]\\Documents" &&
					pr.Profile.OutputLocation.FileName == "&[DocName(0)].&[ImageType]" &&
					pr.Profile.PostProcessing.Mode == PostProcessingModeID.PP_OPEN_CUSTOM_APP &&
					pr.Profile.PostProcessing.CustomAppPath == System.Windows.Forms.Application.ExecutablePath &&
					pr.Profile.PostProcessing.CustomAppParameters == "\"&[OutFile(0)]\"" &&
					(
						(
							pr.Profile.FileFormat.TIFF.ColorSpace == ColorSpaceID.CS_BLACKWHITE && 
							pr.Profile.FileFormat.TIFF.Compression == CompressionID.CMP_CCITTGR4
						) ||
						(
							pr.Profile.FileFormat.TIFF.ColorSpace == ColorSpaceID.CS_TRUECOLOR && 
							pr.Profile.FileFormat.TIFF.Compression == CompressionID.CMP_FLATE
						) ||
						(
							pr.Profile.FileFormat.PDF.ColorSpace == ColorSpaceID.CS_BLACKWHITE && 
							pr.Profile.FileFormat.PDF.Compression == CompressionID.CMP_CCITTGR4
						) ||
						(
							pr.Profile.FileFormat.PDF.ColorSpace == ColorSpaceID.CS_TRUECOLOR && 
							pr.Profile.FileFormat.PDF.Compression == CompressionID.CMP_FLATE
						) ||
						pr.Profile.FileFormat.PDF.VectorMode
					) &&
					(
						pr.Profile.FileFormat.ActualFormat == FormatID.FMT_PDF ||
						pr.Profile.FileFormat.ActualFormat == FormatID.FMT_TIFF
					);

				Marshal.ReleaseComObject(pr);
				//pr = null;
				return ret;
			}
			catch (Exception ex)
			{
				Log.Logger.WriteEx(ex);
			}

			return true;
		}

		/// <summary>
		///  Проверка профиля принтера
		///  Этот метод безопасен для вызова из WndProc
		/// </summary>
		public static bool CheckPrinterProfileAsync()
		{
			bool res = false;

			var thread = new Thread(() => { res = CheckPrinterProfile(); })
			{
				IsBackground = true
			};

			thread.Start();
			thread.Join();

			return res;
		}

		/// <summary>
		/// Версия принтера.
		///  Этот метод может вызвать ошибку RPC_E_CANTCALLOUT_ININPUTSYNCCALL если вызвается WndProc
		/// </summary>
		/// <returns></returns>
		public static float GetPrinterVersion()
		{
			Console.WriteLine($"{DateTime.Now:HH:mm:ss fff}: GetPrinterVersion printer com exists : {!(objUDC is null)}");
			return objUDC is null ? 0 : objUDC.Version;
		}

		/// <summary>
		/// Версия принтера.
		/// Этот метод безопасен для вызова из WndProc
		/// </summary>
		/// <returns></returns>
		public static float GetPrinterVersionAsync()
		{
			float res = 0;

			var thread = new Thread(() => { res = GetPrinterVersion(); })
			{
				IsBackground = true
			};

			thread.Start();
			thread.Join();

			return res;
		}
	}
}