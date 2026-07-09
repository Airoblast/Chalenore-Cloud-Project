namespace SMSWizardREST.Model
{
    public class Messages()
    {
        public class TransferConversationTeam
        {
            public string ConversationID { get; set; }
            public string NewTeamID { get; set; }
            public string User {  get; set; }

        }
        public class WHEvent
        {
            public string type { get; set; }
            public string @event { get; set; }
        }

        public class WHMessage
        {
            public string id { get; set; }
            public bool from_me { get; set; }
            public string type { get; set; }
            public string chat_id { get; set; }
            public int timestamp { get; set; }
            public string source { get; set; }
            public WHText text { get; set; }
            public string from { get; set; }
            public string from_name { get; set; }
            public int device_id { get; set; }
            public string status { get; set; }
            public WHContext context { get; set; }
            public WHReceiveDocument document { get; set; }
            public WHReceiveImage image { get; set; }

        }

        public class WHReceiveImage
        {
            public string id { get; set; }
            public string mime_type { get; set; }
            public int file_size { get; set; }
            public string sha256 { get; set; }
            public string link { get; set; }
            public string caption { get; set; }
            public int width { get; set; }
            public int height { get; set; }
            public string preview { get; set; }
        }

        public class WHReceiveDocument
        {
            public string id { get; set; }
            public string mime_type { get; set; }
            public int file_size { get; set; }
            public string sha256 { get; set; }
            public string file_name { get; set; }
            public string link { get; set; }
            public string caption { get; set; }
            public string filename { get; set; }
            public int page_count { get; set; }
            public string preview { get; set; }
        }

        public class WHReceiveMSG
        {
            public List<WHMessage>? messages { get; set; }
            public WHEvent? @event { get; set; }
            public string? channel_id { get; set; }
            public string? id { get; set; }
            public bool? from_me { get; set; }
            public string? type { get; set; }
            public string? chat_id { get; set; }
            public int? timestamp { get; set; }
            public string? source { get; set; }
            public int? device_id { get; set; }
            public string? status { get; set; }
            public Text? text { get; set; }
            public string? from { get; set; }
        }

        public class WHContext
        {
            public string quoted_id { get; set; }
            public string quoted_author { get; set; }
            public QuotedContent quoted_content { get; set; }
            public string quoted_type { get; set; }
        }

      

        public class WHText
        {
            public string body { get; set; }
        }

        public class WHStatusUpdate
        {
            public List<WHStatus> statuses { get; set; }
            public WHEvent @event { get; set; }
            public string channel_id { get; set; }
        }

        public class WHStatus
        {
            public string id { get; set; }
            public int code { get; set; }
            public string status { get; set; }
            public string recipient_id { get; set; }
            public string timestamp { get; set; }
        }

        public class MessageQuick
        {
            public string to { get; set; }
            public string body { get; set; }
            public string SendBy { get; set; }
            public string ConversationID { get; set; }
            public string MsgType { get; set; }
            public string SendAsSMS { get; set; }
            public string Pc { get; set; }
            public string? Quoted { get; set; }

        }

        public class MetaTemplateDocument
        {
            public string CellNo { get; set; }
            public string TemplateName { get; set; }
            public string Url { get; set; }
            public string Json { get; set; }
            public string FileName { set; get; }
            public string? BatchID { get; set; }
            public string? FileName2 { get; set; }
            public string? ButtonLink { get; set; }
            public string? ButtonLink2 { get; set; }
            public string? Msg { get; set; }
        }

        public class MetaTemplateImageButton
        {
            public string CellNo { get; set; }
            public string TemplateName { get; set; }
            public string Url { get; set; }
            public string Json { get; set; }
            public string FileName { set; get; }
            public string? BatchID { get; set; }
            public string? ButtonLink { get; set; }
        }

        public class MetaTemplateImage
        {
            public string CellNo { get; set; }
            public string TemplateName { get; set; }
            public string SMSTemplateName { get; set; }
            public string Url { get; set; }
            public string Json { get; set; }
            public string FileName { set; get; }
            public string Base64 { set; get; }
            public string? BatchID { get; set; }
            public Guid? ReffererGuid { get; set; }
        }

        public class MessageQuickDocument
        {
            public string to { get; set; }
            public string? Body { get; set; }
            public string? Media { get; set; }
            public string SendBy { get; set; }
            public string ConversationID { get; set; }
            public string Type { get; set; }
            public string FileName { get; set; }
            public string Fn { get; set; }
            public string Pc { get; set; }
            public string? Quoted { get; set; }

        }


        public class MessageText
        {
            public string to { get; set; }
            public string? quoted { get; set; }
            public int? ephemeral { get; set; }
            public string? edit { get; set; }
            public string body { get; set; }
            public int? typing_time { get; set; }
            public bool? no_link_preview { get; set; }
            public List<string>? mentions { get; set; }
            public bool? view_once { get; set; } = false;
        }

        public class MessageImage
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string? edit { get; set; }
            public string media { get; set; }
            public string? mime_type { get; set; }
            public string? caption { get; set; }
            public string? preview { get; set; }
            public int? width { get; set; }
            public int? height { get; set; }
            public List<string>? mentions { get; set; }
            public bool? view_once { get; set; }
        }

        public class MessageGif
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public string media { get; set; }
            public string mime_type { get; set; }
            public string caption { get; set; }
            public string preview { get; set; }
            public int? width { get; set; }
            public int? height { get; set; }
            public bool? autoplay { get; set; }
            public bool? view_once { get; set; }
        }

        public class MessageAudio
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public string media { get; set; }
            public string mime_type { get; set; }
            public int? seconds { get; set; }
            public string background_color { get; set; }
            public bool? view_once { get; set; }
        }

        public class MessageDocument
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public string media { get; set; }
            public string mime_type { get; set; }
            public string caption { get; set; }
            public string filename { get; set; }
            public bool? view_once { get; set; }
        }

        public class MessageLinkPreview
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public string body { get; set; }
            public string title { get; set; }
            public string description { get; set; }
            public string canonical { get; set; }
            public string preview { get; set; }
            public string media { get; set; }
            public string mime_type { get; set; }
            public List<string> mentions { get; set; }
            public bool? view_once { get; set; }
        }

        public class MessageLocation
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public int? latitude { get; set; }
            public int? longitude { get; set; }
            public string address { get; set; }
            public string name { get; set; }
            public string url { get; set; }
            public string preview { get; set; }
            public int? accuracy { get; set; }
            public int? speed { get; set; }
            public int? degrees { get; set; }
            public string comment { get; set; }
            public bool? view_once { get; set; }
        }

        public class MessageContact
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public string name { get; set; }
            public string vcard { get; set; }
            public bool? view_once { get; set; }
        }


        public class List_CL
        {
            public string name { get; set; }
            public string vcard { get; set; }
        }

        public class MessageContact_List
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public List<List_CL> list { get; set; }
            public bool? view_once { get; set; }
        }

        public class MessagePoll
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public string title { get; set; }
            public List<string> options { get; set; }
            public int? count { get; set; }
            public bool? view_once { get; set; }
        }



        public class Action_i
        {
            public string catalog_id { get; set; }
            public string product_id { get; set; }
        }

        public class Body_i
        {
            public string text { get; set; }
        }

        public class Footer_i
        {
            public string text { get; set; }
        }

        public class MessageInteractive
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public Body_i body { get; set; }
            public Footer_i footer { get; set; }
            public Action_i action { get; set; }
            public bool? view_once { get; set; }
        }

        public class MessageSticker
        {
            public string to { get; set; }
            public string quoted { get; set; }
            public int? ephemeral { get; set; }
            public string edit { get; set; }
            public string media { get; set; }
            public string mime_type { get; set; }
            public bool? animated { get; set; }
            public int? width { get; set; }
            public int? height { get; set; }
            public bool? view_once { get; set; }
        }

        public class Messagestory
        {
            public string media { get; set; }
            public string mime_type { get; set; }
            public string caption { get; set; }
            public string preview { get; set; }
            public int? width { get; set; }
            public int? height { get; set; }
            public List<string> contacts { get; set; }
            public string background_color { get; set; }
            public string caption_color { get; set; }
            public string font_type { get; set; }
        }

        public class MessageForward
        {
            public string to { get; set; }
            public bool? force { get; set; }
        }

        public class MessageForwardSuccess
        {
            public string to { get; set; }
            public bool? force { get; set; }
        }

        public class MessageReaction
        {
            public string emoji { get; set; }
        }

        public class MessageStarSuccess
        {
            public bool? starred { get; set; }
        }

        public class MessagePut
        {
            public bool? success { get; set; }
        }

        public class SendRoot
        {
            public bool? sent { get; set; }
            public Message message { get; set; }
        }
        public class Action
        {
            public string catalog_id { get; set; }
            public string product_id { get; set; }
            public string target { get; set; }
            public string type { get; set; }
            public string emoji { get; set; }
            public int? ephemeral { get; set; }
            public string edited_type { get; set; }
            public EditedContent edited_content { get; set; }
            public List<string> votes { get; set; }
        }

        public class Ad
        {
            public string advertiser_name { get; set; }
            public string media_type { get; set; }
            public string preview { get; set; }
            public string preview_url { get; set; }
            public string title { get; set; }
            public string body { get; set; }
            public string media_url { get; set; }
            public Source source { get; set; }
            public bool? auto_reply { get; set; }
            public bool? attrib { get; set; }
            public string ctwa { get; set; }
            public string @ref { get; set; }
        }

        public class AdminInvite
        {
            public string body { get; set; }
            public string newsletter_id { get; set; }
            public string newsletter_name { get; set; }
            public int? expiration { get; set; }
            public string preview { get; set; }
        }

        public class Audio
        {
            public string id { get; set; }
            public string link { get; set; }
            public string mime_type { get; set; }
            public int? file_size { get; set; }
            public string file_name { get; set; }
            public string sha256 { get; set; }
            public int? timestamp { get; set; }
            public int? seconds { get; set; }
            public int? recording_time { get; set; }
            public bool? view_once { get; set; }
        }

        public class Body
        {
            public string text { get; set; }
        }

        public class Button
        {
            public string type { get; set; }
            public string title { get; set; }
            public string id { get; set; }
            public string text { get; set; }
            public string url { get; set; }
            public string phone_number { get; set; }
        }

        public class Catalog
        {
            public string body { get; set; }
            public string url { get; set; }
            public string id { get; set; }
            public string link { get; set; }
            public string sha256 { get; set; }
            public string catalog_id { get; set; }
            public string invite_code { get; set; }
            public string title { get; set; }
            public string description { get; set; }
            public string canonical { get; set; }
            public string preview { get; set; }
            public bool? view_once { get; set; }
        }

        public class Contact
        {
            public string name { get; set; }
            public string vcard { get; set; }
            public bool? view_once { get; set; }
        }

        public class ContactList
        {
            public List<List> list { get; set; }
            public bool? view_once { get; set; }
        }

        public class Context
        {
            public bool? forwarded { get; set; }
            public int? forwarding_score { get; set; }
            public List<string> mentions { get; set; }
            public Ad ad { get; set; }
            public Conversion conversion { get; set; }
            public string quoted_id { get; set; }
            public string quoted_type { get; set; }
            public QuotedContent quoted_content { get; set; }
            public string quoted_author { get; set; }
            public int? ephemeral { get; set; }
        }

        public class Conversion
        {
            public string source { get; set; }
            public string data { get; set; }
            public int? delay { get; set; }
        }

        public class Document
        {
            public string id { get; set; }
            public string link { get; set; }
            public string mime_type { get; set; }
            public int? file_size { get; set; }
            public string file_name { get; set; }
            public string sha256 { get; set; }
            public int? timestamp { get; set; }
            public string caption { get; set; }
            public string filename { get; set; }
            public int? page_count { get; set; }
            public string preview { get; set; }
            public List<Button> buttons { get; set; }
            public bool? view_once { get; set; }
        }

        public class EditedContent
        {
            public string body { get; set; }
            public List<Button> buttons { get; set; }
            public List<Section> sections { get; set; }
            public string button { get; set; }
            public bool? view_once { get; set; }
        }

        public class Footer
        {
            public string text { get; set; }
        }

        public class Gif
        {
            public string id { get; set; }
            public string link { get; set; }
            public string mime_type { get; set; }
            public int? file_size { get; set; }
            public string file_name { get; set; }
            public string sha256 { get; set; }
            public int? timestamp { get; set; }
            public string caption { get; set; }
            public string preview { get; set; }
            public int? width { get; set; }
            public int? height { get; set; }
            public int? seconds { get; set; }
            public bool? autoplay { get; set; }
            public List<Button> buttons { get; set; }
            public bool? view_once { get; set; }
        }

        public class GroupInvite
        {
            public string body { get; set; }
            public string url { get; set; }
            public string id { get; set; }
            public string link { get; set; }
            public string sha256 { get; set; }
            public string catalog_id { get; set; }
            public string invite_code { get; set; }
            public string title { get; set; }
            public string description { get; set; }
            public string canonical { get; set; }
            public string preview { get; set; }
            public bool? view_once { get; set; }
        }

        public class Header
        {
            public string type { get; set; }
            public Text text { get; set; }
            public Image image { get; set; }
            public Video video { get; set; }
            public Document document { get; set; }
            public Location location { get; set; }
        }

        public class Hsm
        {
            public Header header { get; set; }
            public string body { get; set; }
            public string footer { get; set; }
            public List<Button> buttons { get; set; }
        }

        public class Image
        {
            public string id { get; set; }
            public string link { get; set; }
            public string mime_type { get; set; }
            public int? file_size { get; set; }
            public string file_name { get; set; }
            public string sha256 { get; set; }
            public int? timestamp { get; set; }
            public string caption { get; set; }
            public string preview { get; set; }
            public int? width { get; set; }
            public int? height { get; set; }
            public List<Button> buttons { get; set; }
            public bool? view_once { get; set; }
        }

        public class Interactive
        {
            public Body body { get; set; }
            public Footer footer { get; set; }
            public Action action { get; set; }
            public string id { get; set; }
            public string link { get; set; }
            public string mime_type { get; set; }
            public int? file_size { get; set; }
            public string file_name { get; set; }
            public string sha256 { get; set; }
            public int? timestamp { get; set; }
            public bool? view_once { get; set; }
        }

        public class Label
        {
            public string id { get; set; }
            public string name { get; set; }
            public string color { get; set; }
            public int? count { get; set; }
        }

        public class LinkPreview
        {
            public string body { get; set; }
            public string url { get; set; }
            public string id { get; set; }
            public string link { get; set; }
            public string sha256 { get; set; }
            public string catalog_id { get; set; }
            public string invite_code { get; set; }
            public string title { get; set; }
            public string description { get; set; }
            public string canonical { get; set; }
            public string preview { get; set; }
            public bool? view_once { get; set; }
        }

        public class List
        {
            public string name { get; set; }
            public string vcard { get; set; }
        }

        public class LiveLocation
        {
            public int? latitude { get; set; }
            public int? longitude { get; set; }
            public int? accuracy { get; set; }
            public int? speed { get; set; }
            public int? degrees { get; set; }
            public string caption { get; set; }
            public int? sequence_number { get; set; }
            public int? time_offset { get; set; }
            public string preview { get; set; }
            public bool? view_once { get; set; }
        }

        public class Location
        {
            public int? latitude { get; set; }
            public int? longitude { get; set; }
            public string address { get; set; }
            public string name { get; set; }
            public string url { get; set; }
            public string preview { get; set; }
            public int? accuracy { get; set; }
            public int? speed { get; set; }
            public int? degrees { get; set; }
            public string comment { get; set; }
            public bool? view_once { get; set; }
        }

        public class Message
        {
            public string id { get; set; }
            public string type { get; set; }
            public string subtype { get; set; }
            public string chat_id { get; set; }
            public string from { get; set; }
            public bool? from_me { get; set; }
            public string from_name { get; set; }
            public string source { get; set; }
            public int? timestamp { get; set; }
            public int? device_id { get; set; }
            public string status { get; set; }
            public Text text { get; set; }
            public Image image { get; set; }
            public Video video { get; set; }
            public Short @short { get; set; }
            public Gif gif { get; set; }
            public Audio audio { get; set; }
            public Voice voice { get; set; }
            public Document document { get; set; }
            public LinkPreview link_preview { get; set; }
            public Sticker sticker { get; set; }
            public Location location { get; set; }
            public LiveLocation live_location { get; set; }
            public Contact contact { get; set; }
            public ContactList contact_list { get; set; }
            public Interactive interactive { get; set; }
            public Poll poll { get; set; }
            public Hsm hsm { get; set; }
            public msgSystem system { get; set; }
            public Order order { get; set; }
            public GroupInvite group_invite { get; set; }
            public AdminInvite admin_invite { get; set; }
            public Product product { get; set; }
            public Catalog catalog { get; set; }
            public Action action { get; set; }
            public Context context { get; set; }
            public List<Reaction> reactions { get; set; }
            public List<Label> labels { get; set; }
        }

        public class Order
        {
            public string order_id { get; set; }
            public string seller { get; set; }
            public string title { get; set; }
            public string text { get; set; }
            public string token { get; set; }
            public int? item_count { get; set; }
            public string currency { get; set; }
            public int? total_price { get; set; }
            public string status { get; set; }
            public string preview { get; set; }
        }

        public class Poll
        {
            public string title { get; set; }
            public List<string> options { get; set; }
            public int? vote_limit { get; set; }
            public int? total { get; set; }
            public List<Result> results { get; set; }
            public bool? view_once { get; set; }
        }

        public class Product
        {
            public string catalog_id { get; set; }
            public string product_id { get; set; }
        }

        public class ProductItem
        {
            public string catalog_id { get; set; }
            public string product_id { get; set; }
            public string type { get; set; }
        }

        public class QuotedContent
        {
            public string body { get; set; }
            public List<Button> buttons { get; set; }
            public List<Section> sections { get; set; }
            public string button { get; set; }
            public bool? view_once { get; set; }
        }

        public class Reaction
        {
            public string id { get; set; }
            public string emoji { get; set; }
            public string group_key { get; set; }
            public int? t { get; set; }
            public bool? unread { get; set; }
            public int? count { get; set; }
        }

        public class Result
        {
            public string id { get; set; }
            public string name { get; set; }
            public int? count { get; set; }
            public List<string> voters { get; set; }
        }

        public class GetMsgRoot
        {
            public List<Message> messages { get; set; }
            public int? count { get; set; }
            public int? total { get; set; }
            public int? offset { get; set; }
        }

        public class Row
        {
            public string title { get; set; }
            public string description { get; set; }
            public string id { get; set; }
        }

        public class Section
        {
            public string title { get; set; }
            public List<Row> rows { get; set; }
            public List<ProductItem> product_items { get; set; }
        }

        public class Short
        {
            public string id { get; set; }
            public string link { get; set; }
            public string mime_type { get; set; }
            public int? file_size { get; set; }
            public string file_name { get; set; }
            public string sha256 { get; set; }
            public int? timestamp { get; set; }
            public string caption { get; set; }
            public string preview { get; set; }
            public int? width { get; set; }
            public int? height { get; set; }
            public int? seconds { get; set; }
            public bool? autoplay { get; set; }
            public List<Button> buttons { get; set; }
            public bool? view_once { get; set; }
        }

        public class Source
        {
            public string id { get; set; }
            public string type { get; set; }
            public string url { get; set; }
        }

        public class Sticker
        {
            public string id { get; set; }
            public string link { get; set; }
            public string mime_type { get; set; }
            public int? file_size { get; set; }
            public string file_name { get; set; }
            public string sha256 { get; set; }
            public int? timestamp { get; set; }
            public bool? animated { get; set; }
            public int? width { get; set; }
            public int? height { get; set; }
            public string preview { get; set; }
            public bool? view_once { get; set; }
        }

        public class msgSystem
        {
            public string body { get; set; }
        }

        public class Text
        {
            public string body { get; set; }
            public List<Button> buttons { get; set; }
            public List<Section> sections { get; set; }
            public string button { get; set; }
            public bool? view_once { get; set; }
        }

        public class Video
        {
            public string id { get; set; }
            public string link { get; set; }
            public string mime_type { get; set; }
            public int? file_size { get; set; }
            public string file_name { get; set; }
            public string sha256 { get; set; }
            public int? timestamp { get; set; }
            public string caption { get; set; }
            public string preview { get; set; }
            public int? width { get; set; }
            public int? height { get; set; }
            public int? seconds { get; set; }
            public bool? autoplay { get; set; }
            public List<Button> buttons { get; set; }
            public bool? view_once { get; set; }
        }

        public class Voice
        {
            public string id { get; set; }
            public string link { get; set; }
            public string mime_type { get; set; }
            public int? file_size { get; set; }
            public string file_name { get; set; }
            public string sha256 { get; set; }
            public int? timestamp { get; set; }
            public int? seconds { get; set; }
            public int? recording_time { get; set; }
            public bool? view_once { get; set; }
        }









    }

}
