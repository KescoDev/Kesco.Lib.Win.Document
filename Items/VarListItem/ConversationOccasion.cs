using System;
using System.Collections.Generic;
using System.Linq;

namespace Kesco.Lib.Win.Document.Items.VarListItem
{
        public class ConversationOccasion
        {
                private readonly List<Letter> letters;

                public ConversationOccasion()
                {
                        letters = new List<Letter>();
                }

                public ConversationOccasion(IEnumerable<Letter> letters)
                {
                        this.letters = letters.ToList();
                }

                public string ConversationId
                {
                        get; set;
                }
                public string ConversationTopic
                {
                        get; set;
                }
                public DateTime ConversationDate
                {
                        get; set;
                }

                public List<Letter> Letters => letters;
        }
}