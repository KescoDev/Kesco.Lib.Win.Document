using System;

namespace Kesco.Lib.Win.Document.Items.VarListItem
{
        public enum Direction
        {
                No = 0,
                Incoming = 1,
                Outgoing = 2
        }

        public class FaxOccasions
        {
                private Func<Direction, string> directionNameTranslator = (dir) => dir == Direction.No ? string.Empty : dir.ToString();

                public string Sender
                {
                        get; set;
                }
                public string Recipient
                {
                        get; set;
                }
                public string SenderContact
                {
                        get; set;
                }
                public string RecipientContact
                {
                        get; set;
                }
                public string SendTime
                {
                        get; set;
                }
                public Direction Direction
                {
                        get; set;
                }

                private string GetReceiverField()
                {
                        if (!string.IsNullOrEmpty(Recipient))
                        {
                                if (!string.IsNullOrEmpty(RecipientContact))
                                {
                                        return $"{Recipient} ({RecipientContact})";
                                }
                                else
                                {
                                        return Recipient;
                                }
                        }
                        else if (!string.IsNullOrEmpty(RecipientContact))
                        {
                                return RecipientContact;
                        }

                        return string.Empty;
                }

                public void SetDirectionNameTranslator(Func<Direction, string> transtator)
                {
                        if (!(transtator is null))
                        {
                                directionNameTranslator = transtator;
                        }
                }

                public string[] ToStringArray => new string[] { Sender, SenderContact, GetReceiverField(), SendTime, directionNameTranslator(Direction) };
        }
}