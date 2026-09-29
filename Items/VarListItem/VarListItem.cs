using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using Microsoft.Exchange.WebServices.Data;
using Kesco.Lib.Win.Document.PropertiesDialogs;
using Kesco.Lib.Win.Document.Components;
using Kesco.Lib.Win.DocumentImageEditor.Models;

namespace Kesco.Lib.Win.Document.Items.VarListItem
{
        public class VariantListItem : ListItem
        {
                private readonly DocumentModelItem documentModelParent = null;
                private readonly List<EmailOccasion> sendOccasions = new List<EmailOccasion>();
                private readonly List<ConversationOccasion> conversationOccasions = new List<ConversationOccasion>();
                private readonly List<DownloadOccasion> downloadOccasions = new List<DownloadOccasion>();
                private readonly List<PrintOccasion> printOccasions = new List<PrintOccasion>();
                private readonly List<FaxOccasions> faxOccasions = new List<FaxOccasions>();
                private readonly Dictionary<string, int> indexedConversations = new Dictionary<string, int>();
                private string imageType;
                private int imageFileSize;
                private int pagesAmount;
                private bool canSetTooltip = false;//чтобы установка тултипа не срабатывала когда не нужно

                #region Properties
                public DocumentModelItem DocumentModelItemParent => documentModelParent;
		public bool IsPDF => imageType.Equals(DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Pdf).ToLower(), StringComparison.OrdinalIgnoreCase);
		public bool IsData => Type == VariantType.Data;
		public bool Is1S => Type == VariantType.ICConnect || Type == VariantType.ICMRConnect;
		public DateTime CreateTime { get; set; }
		public DateTime EditedTime { get; set; }
                public bool Printed { get; set; }
		public VariantType Type { get; set; }
                
                public string ImageType
                {
                        get
                        {
                                return imageType;
                        }
                        set
                        {
                                imageType = value.ToUpper();

                                if (canSetTooltip)
                                {
                                        SetTooltip();
                                }
                        }
                }

                public int ImageFileSize
                {
                        get
                        {
                                return imageFileSize;
                        }
                        set
                        {
                                imageFileSize = value;

                                if (canSetTooltip)
                                {
                                        SetTooltip();
                                }
                        }
                }

                public int PagesAmount
                {
                        get
                        {
                                return pagesAmount;
                        }
                        set
                        {
                                pagesAmount = value;

                                if (canSetTooltip)
                                {
                                        SetTooltip();
                                }
                        }
                }

                public bool IsImage
                {
                        get
                        {
                                switch (Type)
                                {
                                        case VariantType.Image:
                                        case VariantType.ImageOriginal:
                                        case VariantType.ImageOriginalPrinted:
                                        case VariantType.ImagePrinted:
                                        case VariantType.MainImage:
                                        case VariantType.MainImageOriginal:
                                        case VariantType.MainImageOriginalPrinted:
                                        case VariantType.MainImagePrinted:
                                                return true;
                                }

                                return false;
                        }
                }

                public bool IsMainImage
                {
                        get
                        {
                                switch (Type)
                                {
                                        case VariantType.MainImage:
                                        case VariantType.MainImageOriginal:
                                        case VariantType.MainImageOriginalPrinted:
                                        case VariantType.MainImagePrinted:
                                                return true;
                                }

                                return false;
                        }
                }

		#region SpreadOut properties
		public List<EmailOccasion> SendOccasions => sendOccasions;
		public bool HasBeenSent => sendOccasions.Any();
		public List<DownloadOccasion> DownloadOccasions => downloadOccasions;
		public bool HasBeenDownloaded => downloadOccasions.Any();
		public List<PrintOccasion> PrintOccasions => printOccasions;
		public bool HasBeenPrinted => printOccasions.Any();
		public List<FaxOccasions> FaxOccasions => faxOccasions;
		public bool HasBeenFaxed => faxOccasions.Any();
		public List<ConversationOccasion> ConversationOccasions => conversationOccasions;
		public bool HasBeenConversated => conversationOccasions.Any();
		public Dictionary<string, int> IndexedConversations => indexedConversations;
		public bool HasBeenSpreadOut => HasBeenSent || HasBeenDownloaded || HasBeenPrinted || HasBeenFaxed;
		#endregion
		#endregion

		public VariantListItem(int id, VariantType type, string text, ExchangeService exchangeService = null, IEnumerable<Folder> validFolders = null, bool needToSetExtendedProperties = false)
                    : base(id, text)
                {
			var TIFextension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Tiff);
			ImageType = TIFextension;
                        EditedTime = DateTime.MinValue;
                        CreateTime = DateTime.MinValue;
                        Type = type;
                        BackColor = Color.Transparent;

			SetOccasions(exchangeService, validFolders, needToSetExtendedProperties);
			SetTooltip();
                }

                //изображения
		public VariantListItem(DocumentModelItem dmi, bool canShowSplit, ExchangeService exchangeService = null, IEnumerable<Folder> validFolders = null, bool needToSetExtendedProperties = false)
                        : base(dmi.ID, "")
		{
                        documentModelParent = dmi;
			Type = (VariantType)dmi.VariantType;

                        if (dmi.IsImage)
                        {
                                BackColor = Color.Transparent;
                                CreateTime = dmi.CreateTime;
                                EditedTime = dmi.EditedTime;
                                Printed = dmi.PrintIndex > 0;
                                ImageType = dmi.ImageType;
                                PagesAmount = dmi.PagesAmount;
                                ImageFileSize = dmi.ImageFileSize;
                                Text = $"{dmi.CreateTime.ToLocalTime():dd.MM.yyyy}";

                                AdjustImageType(dmi, canShowSplit);
                                SetOccasions(exchangeService, validFolders, needToSetExtendedProperties);
                                SetTooltip();
                        }
                        else if (dmi.IsData)
                        {
                                Text = DocumentEnvironment.StringResources.GetString("EForm");
				ImageIndex = (int)Type;
			}
			else if (dmi.Is1S)
                        {
                                Text = dmi.Text;
				ImageIndex = dmi.ImageIndex;
			}
		}

		#region public methods
		public void SetEmailOccasions()
                {
                        if (!IsImage)
                        {
                                return;
                        }

                        sendOccasions.Clear();

                        using (DataTable dt = DocumentEnvironment.LogEmailData.GetLogForImage(this.ID))
                        using (DataTableReader dr = dt.CreateDataReader())
                        {
                                while (dr.Read())
                                {
                                        var sendOccasion = new EmailOccasion()
                                        {
                                                Sender = DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName == "ru" ?
                                                        $"{dr["ФИО"]}" :
                                                        $"{dr["IOF"]}",
                                                Receiver = $"{dr[DocumentEnvironment.LogEmailData.RecieverField]}",
                                                Contact = $"{dr[DocumentEnvironment.LogEmailData.NameField]}",
                                                SendTime =
                                                        (dr[DocumentEnvironment.LogEmailData.SendTimeField] is null) ?
                                                        string.Empty :
                                                        $"{((DateTime)dr[DocumentEnvironment.LogEmailData.SendTimeField]).ToLocalTime():dd.MM.yyyy HH:mm:ss}"
                                        };

                                        sendOccasions.Add(sendOccasion);
                                }
                        }
                }

                public void SetFaxOccasions()
                {
                        if (!IsImage)
                        {
                                return;
                        }

                        faxOccasions.Clear();

                        using (DataTable dt = DocumentEnvironment.LogFaxData.GetLogForImage(this.ID))
                        using (DataTableReader dr = dt.CreateDataReader())
                        {
                                while (dr.Read())
                                {
                                        var d = dr[DocumentEnvironment.LogFaxData.DirectionField];
                                        var direction = (Direction)(d is null ? 0 : ((int)d) % 3);

                                        var faxOccasion = new FaxOccasions()
                                        {
                                                Sender = $"{dr[DocumentEnvironment.LogFaxData.SenderField]}",
                                                SenderContact = $"{dr[DocumentEnvironment.LogFaxData.SenderAddressField]}",
                                                Recipient = $"{dr[DocumentEnvironment.LogFaxData.RecipientField]}",
                                                RecipientContact = $"{dr[DocumentEnvironment.LogFaxData.RecipientAddressField]}",
                                                SendTime =
                                                        (dr[DocumentEnvironment.LogFaxData.SendTimeField] is null) ?
                                                        string.Empty :
                                                        $"{((DateTime)dr[DocumentEnvironment.LogFaxData.SendTimeField]).ToLocalTime():dd.MM.yyyy HH:mm:ss}",
                                                Direction = direction,
                                        };

                                        faxOccasions.Add(faxOccasion);
                                }
                        }
                }

                public void SetDownloadOccasions()
                {
                        if (!IsImage)
                        {
                                return;
                        }

                        downloadOccasions.Clear();

                        using (DataTable dt = DocumentEnvironment.LogDownloadData.GetLogForImage(this.ID))
                        using (DataTableReader dr = dt.CreateDataReader())
                        {
                                while (dr.Read())
                                {
                                        var downloadOccasion = new DownloadOccasion()
                                        {
                                                Saver =
                                                        DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName == "ru" ?
                                                        $"{dr["ФИО"]}" :
                                                        $"{dr["IOF"]}",
                                                DownLoadPath = $"{dr[DocumentEnvironment.LogDownloadData.NameField]}",
                                                DownloadReason = $"{dr[DocumentEnvironment.LogDownloadData.DescriptionField]}",
                                                DownloadTime =
                                                        (dr[DocumentEnvironment.LogDownloadData.SaveTimeField] is null) ?
                                                        string.Empty :
                                                        $"{((DateTime)dr[DocumentEnvironment.LogDownloadData.SaveTimeField]).ToLocalTime():dd.MM.yyyy HH:mm:ss}",
                                        };

                                        downloadOccasions.Add(downloadOccasion);
                                }
                        }
                }

                public void SetPrintOccasions()
                {
                        if (!IsImage)
                        {
                                return;
                        }

                        printOccasions.Clear();

                        using (DataTable dt = DocumentEnvironment.LogPrintData.GetLogForImage(this.ID))
                        using (DataTableReader dr = dt.CreateDataReader())
                        {
                                while (dr.Read())
                                {
                                        var printOccasion = new PrintOccasion()
                                        {
                                                PrintedBy =
                                                        DocumentEnvironment.CurCultureInfo.TwoLetterISOLanguageName == "ru" ?
                                                        $"{dr["ФИО"]}" :
                                                        $"{dr["IOF"]}",
                                                Printer = $"{dr[DocumentEnvironment.LogPrintData.NameField]}",
                                                DownloadReason = $"{dr[DocumentEnvironment.LogPrintData.DescriptionField]}",
                                                PrintedTime =
                                                        (dr[DocumentEnvironment.LogPrintData.EditedField] is null) ?
                                                        string.Empty :
                                                        $"{((DateTime)dr[DocumentEnvironment.LogPrintData.EditedField]).ToLocalTime():dd.MM.yyyy HH:mm:ss}",
                                        };

                                        printOccasions.Add(printOccasion);
                                }
                        }
                }

                public void SetConversationOccasions(ExchangeService service, IEnumerable<Folder> validFolders, bool needToSetExtendedProperties = false)
                {
                        if (!IsImage || service is null)
                        {
                                return;
                        }

                        var conversationDictionary = MakeConversationDictionaryWithLogEmail(this.ID);
                        _ = SetupConversationDictionaryWithExchangeServer(service, conversationDictionary, validFolders);

                        conversationOccasions.Clear();
                        indexedConversations.Clear();

                        foreach (var pair in conversationDictionary)
                        {
                                if (pair.Value.Any())
                                {
                                        var items = pair.Value.Values.OrderBy(x => x.EmailMessage.DateTimeSent).ToList();
                                        var firstEmailMessage = items.First().EmailMessage;

                                        if (needToSetExtendedProperties)
                                        {
                                                SetExtendedProperties(pair.Value, service);
                                        }

                                        var conversationOccasion = new ConversationOccasion(items)
                                        {
                                                ConversationDate = firstEmailMessage.DateTimeSent,
                                                ConversationId = pair.Key,
                                                ConversationTopic = firstEmailMessage.ConversationTopic,
                                        };

                                        conversationOccasions.Add(conversationOccasion);
                                }
                        }

                        conversationOccasions
                                .Sort(new Comparison<ConversationOccasion>(
                                        (x, y) => x.ConversationDate.CompareTo(y.ConversationDate)));

                        for (var i = 0; i < conversationOccasions.Count(); i++)
                        {
                                indexedConversations[conversationOccasions[i].ConversationId] = i;
                        }
                }
                #endregion

                #region Exchange
                private static Dictionary<string, Dictionary<string, Letter>> MakeConversationDictionaryWithLogEmail(int imageId)
                {
                        var result = new Dictionary<string, Dictionary<string, Letter>>();
                        var currentEmployeeId = DocumentEnvironment.CurEmp.ID;

                        using (DataTable dt = DocumentEnvironment.LogEmailData.GetLogForImageAndEmploee(imageId, currentEmployeeId))//не интересуют записи других пользователей
                        using (DataTableReader dr = dt.CreateDataReader())
                        {
                                while (dr.Read())
                                {
                                        var conversationId = $"{dr[DocumentEnvironment.LogEmailData.ConversationIDField]}";

                                        if (string.IsNullOrEmpty(conversationId) || result.ContainsKey(conversationId))//пустой id или уже добавляли в словарь
                                        {
                                                continue;
                                        }

                                        result[conversationId] = new Dictionary<string, Letter>();
                                }
                        }

                        return result;
                }

                private Dictionary<string, Dictionary<string, Letter>> SetupConversationDictionaryWithExchangeServer(
                        ExchangeService service, Dictionary<string, Dictionary<string, Letter>> result, IEnumerable<Folder> folders)
                {
                        if (service is null || !result.Any() || folders is null)
                        {
                                return result;
                        }

                        foreach (var folder in folders)
                        {
                                result = SetupConversationDictionaryWithExchangeServer(service, result, folder);
                        }

                        return result;
                }

                private Dictionary<string, Dictionary<string, Letter>> SetupConversationDictionaryWithExchangeServer(
                        ExchangeService service, Dictionary<string, Dictionary<string, Letter>> result, Folder folder)
                {
                        if (service is null || !result.Any())
                        {
                                return result;
                        }

                        var itemsAmount = 100;
                        var itemsOffset = 0;
                        var canSearchItems = true;

                        while (canSearchItems)
                        {
                                var iv = new ItemView(itemsAmount, itemsOffset);
                                var items = service.FindItems(folder.Id, iv);

                                if (items.Count() < itemsAmount)//чтобы не делать следующую итерацию поиска
                                {
                                        canSearchItems = false;
                                }

                                foreach (var item in items)
                                {
                                        var conversationId = item.ConversationId.UniqueId;
                                        var itemId = item.Id.UniqueId;

                                        if (!string.IsNullOrEmpty(conversationId) && result.ContainsKey(conversationId))//нашли совпадение
                                        {
                                                var co_items = result[conversationId];

                                                if (!co_items.ContainsKey(itemId))
                                                {
                                                        co_items[itemId] = new Letter((EmailMessage)item, folder);
                                                }
                                        }
                                }

                                itemsOffset += itemsAmount;//чтобы взять следующую порцию
                        }

                        return result;
                }

                private void SetExtendedProperties(Dictionary<string, Letter> dictionary, ExchangeService service)
                {
                        var ids = dictionary.Values.Select(x => x.EmailMessage.Id).ToList();

                        ExtendedPropertyDefinition uidExtendedPropertyDefinition = new ExtendedPropertyDefinition(1, MapiPropertyType.String);

                        var response = service.BindToItems(
                                ids,
                                new PropertySet(
                                        BasePropertySet.IdOnly,
                                        uidExtendedPropertyDefinition
                                        ));

                        foreach (var i in response)
                        {
                                if (i.Item.ExtendedProperties.Any())
                                {
                                        if (i.Item.TryGetProperty(uidExtendedPropertyDefinition, out object prop))
                                        {
                                                dictionary[i.Item.Id.UniqueId].EmailMessage.SetExtendedProperty(uidExtendedPropertyDefinition, prop);
                                        }
                                }
                        }
                }
                #endregion

                private void AdjustImageType(DocumentModelItem dmi, bool canShowSplit)
                {
			Printed = dmi.PrintIndex > 0;

                        if (Printed)
                        {
                                Text = $"{DocumentEnvironment.PrintData.GetField(DocumentEnvironment.PrintData.NameField, dmi.PrintIndex)}";
                        }

			switch (dmi.IsMainImage, dmi.ArchiveID != 0, Printed)
                        {
                                case (true, true, true):
					Type = VariantType.MainImageOriginalPrinted;
					ImageIndex = (int)Type;
					break;
				case (true, true, false):
					Type = VariantType.MainImageOriginal;
					ImageIndex = canShowSplit ? 8 : (IsPDF ? 20 : (int)Type);
					break;
				case (true, false, true):
					Type = VariantType.MainImagePrinted;
					ImageIndex = (int)Type;
					break;
				case (true, false, false):
					Type = VariantType.MainImage;
					ImageIndex = canShowSplit ? 14 : (IsPDF ? 18 : (int)Type);
					break;
                                case (false, true, true):
					Type = VariantType.ImageOriginalPrinted;
					ImageIndex = (int)Type;
					break;
				case (false, true, false):
					Type = VariantType.ImageOriginal;
					ImageIndex = canShowSplit ? 13 : (IsPDF ? 19 : (int)Type);
					break;
				case (false, false, true):
					Type = VariantType.ImagePrinted;
					ImageIndex = (int)Type;
					break;
				case (false, false, false):
					Type = VariantType.Image;
					ImageIndex = canShowSplit ? 12 : (IsPDF ? 17 : (int)Type);
					break;
			}
		}

                private void SetOccasions(ExchangeService exchangeService, IEnumerable<Folder> validFolders, bool needToSetExtendedProperties)
                {
			if (IsImage)
			{
				SetEmailOccasions();
				SetFaxOccasions();
				SetDownloadOccasions();
				SetPrintOccasions();
				SetConversationOccasions(exchangeService, validFolders, needToSetExtendedProperties);
			}
		}

		private bool IsGenitiveCase(int number)
                {
                        var rest100 = number % 100;

                        switch (rest100)
                        {
                                case 12:
                                case 13:
                                case 14:
                                        return false;
                                default:
                                        var rest10 = rest100 % 10;

                                        switch (rest10)
                                        {
                                                case 2:
                                                case 3:
                                                case 4:
                                                        return true;
                                                default:
                                                        return false;
                                        }
                        }
                }

                private string GetNumberUnitName(int number)
                {
                        var times1 = DocumentEnvironment.StringResources.GetString("time(count)");
                        var timesG = DocumentEnvironment.StringResources.GetString("times(count)_genitive");
                        var timesN = DocumentEnvironment.StringResources.GetString("times(count)_nominative");

                        number = number < 0 ? -number : number;

                        return number == 1 ? times1 : IsGenitiveCase(number) ? timesG : timesN;
                }

                private void SetTooltip()
                {
			ToolTipText = Text;

			var PDFextension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Pdf);
			var TIFextension = DocumentEnvironment.DocImageData.GetStandardExtensionName(ImageFileFormat.Tiff);

			if (IsImage)
                        {
                                var type =
                                        $"{DocumentEnvironment.StringResources.GetString("Properties_PropertiesDocImageDialog_ImageType_Title")}" +
                                        $"{(imageType == PDFextension ? "Adobe Acrobat Document" : "Microsoft Office Document Imaging File")}" +
                                        $" ({imageType})";

                                var size =
                                        $"{DocumentEnvironment.StringResources.GetString("FileSize")}: " +
                                        $"{imageFileSize:N0} {DocumentEnvironment.StringResources.GetString("Byte")}";

                                var pages = $"{(pagesAmount > 0 ? $"{DocumentEnvironment.StringResources.GetString("Pages")}: {pagesAmount}" : string.Empty)}";

                                var scount = SendOccasions.Count;
                                var dcount = DownloadOccasions.Count;
                                var pcount = PrintOccasions.Count;

                                var resources = new ComponentResourceManager(typeof(PropertiesDocImageDialog));

                                var sentName = resources.GetString("tabPageEmailed.Text");
                                var downloadName = resources.GetString("tabPageDownloaded.Text");
                                var printedName = resources.GetString("tabPagePrinted.Text");
                                var faxedName = resources.GetString("tabPageFaxed.Text");

                                var stimes = GetNumberUnitName(scount);
                                var dtimes = GetNumberUnitName(dcount);
                                var ptimes = GetNumberUnitName(pcount);

                                var sent = $"{(HasBeenSent ? $"{System.Environment.NewLine}{sentName} {scount} {stimes}" : string.Empty)}";
                                var downloaded = $"{(HasBeenDownloaded ? $"{System.Environment.NewLine}{downloadName} {dcount} {dtimes}" : string.Empty)}";
                                var printed = $"{(HasBeenPrinted ? $"{System.Environment.NewLine}{printedName} {pcount} {ptimes}" : string.Empty)}";
                                var faxed = $"{(HasBeenFaxed ? $"{System.Environment.NewLine}{faxedName}" : string.Empty)}";

                                ToolTipText =
                                        $"{type}{System.Environment.NewLine}" +
                                        $"{size}{System.Environment.NewLine}" +
                                        $"{pages}" +
                                        $"{sent}" +
                                        $"{downloaded}" +
                                        $"{printed}" +
                                        $"{faxed}";
                        }

			canSetTooltip = true;
		}
	}
}