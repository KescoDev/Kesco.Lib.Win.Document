using Kesco.Lib.Win.Data.DALC.Directory;

using Microsoft.Exchange.WebServices.Data;
using System;
using System.Collections.Generic;
using System.Data;

namespace Kesco.Lib.Win.Document.Components
{
	public class ContactHolder
	{
		private readonly EmailAddress emailAddress = new EmailAddress();
		private readonly int? contactID = null;
		private readonly int? personID = null;
		private readonly string personName = null;
		private readonly int? subordinatePersonId = null;
		private readonly string subordinatePersonName = null;
		private readonly string subordinateDescription = null;
		private readonly DateTime changeTime;
		private readonly ContactType contactType;

		public EmailAddress EmailAddress => emailAddress;
		public int? ContactID => contactID;
		public int? PersonID => personID;
		public string PersonName => personName;
		public int? SubordinatePersonID => subordinatePersonId;
		public string SubordinatePersonName => subordinatePersonName;
		public string SubordinateDescription => subordinateDescription;
		public DateTime ChangeTime => changeTime;

		public ContactType ContactType => contactType;
		public object Tag { get; set; }

		public ContactHolder(string emailAddressAsText, string name)
		{
			this.contactType = ContactType.SimpleEmail;
			this.emailAddress.Address = emailAddressAsText;
			this.changeTime = DateTime.Now;

			if (!string.IsNullOrEmpty(name))
			{
				this.emailAddress.Name = name;
			}
		}

		public ContactHolder(DataRow dr)
		{
			try
			{
				if (
					dr[PersonDALC.RecieverField] is string reciever &&
					dr[PersonDALC.EmailField] is string email &&
					dr[PersonDALC.ContactIDField] is int contactID &&
					dr[PersonDALC.PersonIDField] is int personID &&
					dr[PersonDALC.PersonNameField] is string personName &&
					dr[PersonDALC.ChangeTimeField] is DateTime changeTime &&
					true)
				{
					this.emailAddress = new EmailAddress(PrepareReciever(reciever), email);
					this.contactID = contactID;
					this.personID = personID;
					this.personName = personName;
					this.changeTime = changeTime;
				}
				else
				{
					throw new ArgumentException("It is not a Contact Data");
				}

				if (
					dr[PersonDALC.SubordinatePersonIdField] is int subordinatePersonId &&
					dr[PersonDALC.SubordinatePersonNameField] is string subordinatePersonName &&
					dr[PersonDALC.SubordinateDescriptionField] is string subordinateDescription &&
					true)
				{
					this.subordinatePersonId = subordinatePersonId;
					this.subordinatePersonName = subordinatePersonName;
					this.subordinateDescription = subordinateDescription;
					this.contactType = ContactType.SubordinatePersonEmail;
				}
				else
				{
					this.contactType = ContactType.PersonEmail;
				}
			}
			catch (Exception ex) 
			{
				Data.Env.WriteToLog(ex);
			}
		}

		public static IEnumerable<ContactHolder> GetAllPersonContacts(int personID)
		{
			using (DataTable dt = DocumentEnvironment.PersonData.GetContacts(personID))
			{
				foreach (DataRow dr in dt.Rows)
				{
					yield return new ContactHolder(dr);
				}
			}
		}

		private string PrepareReciever(string reciever)
		{
			reciever = reciever.Replace('\r', ' ');
			reciever = reciever.Replace('\n', ' ');
			
			bool need = true;
			while (need)
			{
				var newReciever = reciever.Replace("  ", " ");
				need = newReciever != reciever;
				reciever = newReciever;
			}

			reciever = reciever.Trim();

			return reciever;
		}

		public override bool Equals(object obj)
		{
			if (obj is ContactHolder ch2)
			{
				if (contactID != ch2.contactID)//или разные значения, или один из них null, а второй -- нет
				{
					return false;
				}
				else if (contactID is null)//оба contactID null
				{
					return emailAddress.Address == ch2.emailAddress.Address;
				}
				else//оба contactID не null и равны
				{
					return true;
				}
			}

			return false;
		}
	}

	public enum ContactType
	{
		SimpleEmail,
		PersonEmail,
		SubordinatePersonEmail,
	}
}
