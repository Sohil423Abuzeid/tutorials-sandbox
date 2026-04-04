using Azure.Core.GeoJson;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.Extensions.ObjectPool;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web;
using System.Windows;
using static System.Net.Mime.MediaTypeNames;

namespace sandbox_code.Services
{
    public class srtProcessingDtoRequset
    {
        public List<String> lines { get; set; } = new List<String>();
        public List<byte> srtLogicLines { get; set; } = new List<byte>();
        public string hashedname { get; set; }

        public string sourceLang { get; set; }

        public string targetLang { get; set; }

        public bool fail {  get; set; } =false;

    }
    public enum lineType
    {
        logicline ,
        puretext,
        translated,
    }
    public enum apisLimits
    {
        google = 5000,
        qwen = 10000,
    }
    public class oneforallsrttests(IConfiguration configuration, HttpClient _httpClient)
    {
        public async Task<IFormFile> translateSrt(IFormFile Srt, string fromLang, string toLang)
        {
            try
            {
                string content;

                using (var reader = new StreamReader(Srt.OpenReadStream()))
                {
                    content = await reader.ReadToEndAsync();
                }
                string hashedName = hashContent(content);

                srtProcessingDtoRequset SrtDTO = await SrtToDto(content);

                SrtDTO.hashedname = hashedName;
                SrtDTO.sourceLang = fromLang;
                SrtDTO.targetLang = toLang;
               


                await translateDto(SrtDTO, fromLang, toLang);


                //int translatedLinesPointer = 0;

                //while (translatedLines[translatedLinesPointer].Trim().IsNullOrEmpty()) translatedLinesPointer++;

                //for (int i = 0; i < SrtDTO.lines.Count(); i++)
                //{
                //    if (!SrtDTO.srtLogicLines[i])
                //    {
                //        SrtDTO.lines[i] = translatedLines[translatedLinesPointer++];
                //        //SrtDTO.lines[i]=await Task.Run( callGoogleApi(SrtDTO.lines[i],toLang,fromLang));
                //    }

                //}


                string finalContent = string.Join("\r\n", SrtDTO.lines);


                await SaveToFile(finalContent, hashedName + toLang);
                return Srt;
            }
            catch (Exception ex)
            {
                throw;
            }
        }
        public async Task SaveToFile(string content, string fileName)
        {
            try
            {

                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    fileName +
                    ".srt"
                );


                System.IO.File.WriteAllText(path, content, new UTF8Encoding(true));

            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task translateDto(srtProcessingDtoRequset dto, string fromLang, string toLang)
        {
            try
            {

                string translatedText;
                string spilter = "|||";
                string spilterend = "\n";
                string tempContent = "";
                int b = 0, a = 0;
                for (int i = 0; i < dto.lines.Count(); i++)
                {
                    if (dto.srtLogicLines[i]==(byte)lineType.puretext)
                    {
                        if (tempContent.Length + spilter.Count() + spilterend.Count() + dto.lines[i].Length >= (int)apisLimits.qwen)
                        {
                            b += a;
                            a = 0;

                            translatedText= await CallQwenAsync("csk-kndrk29x6x3pfv89j94mhc62ytjnh226cjjcmvvwxvdf464d", tempContent, fromLang, toLang);
                            await replacLines(translatedText, dto);
                            Console.WriteLine(b);
                            Console.WriteLine("we are wating here");

                            Console.WriteLine(translatedText.Split(spilterend).ToList().Count);
                            Console.WriteLine(tempContent);
                            await Task.Delay(65000);

                            tempContent = "";

                            i--;
                        }
                        else
                        {
                            tempContent += $"[{i}]" + dto.lines[i]+ spilterend;
                            a++;
                        }
                    }
                }
                translatedText = await CallQwenAsync("csk-kndrk29x6x3pfv89j94mhc62ytjnh226cjjcmvvwxvdf464d", tempContent, fromLang, toLang);
                await replacLines(translatedText, dto);

                int failCount = dto.srtLogicLines.Where(x => x == (byte)lineType.puretext).Count();
                
                if(dto.fail)
                {
                    await checkAllLines(dto);
                    return;
                }

                if (failCount > 20)
                {
                    Console.WriteLine("fail :"+failCount);
                    dto.fail= true;
                    await translateDto(dto, fromLang, toLang);
                }
                else
                    await checkAllLines(dto);



            }
            catch (Exception ex)
            {
                throw;
            }
        }
        public async Task replacLines(string translatedText ,srtProcessingDtoRequset srt)
        {
            try
            {
                List<string> translatedLines = translatedText.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
                for (int i = 0; i < translatedLines.Count(); i++)
                {
                    int index;
                    if (int.TryParse(translatedLines[i].Split("]")[0].Remove(0,1), out index))
                    {
                        srt.lines[index] = translatedLines[i].Split("]")[1];
                        srt.srtLogicLines[index] = (byte)lineType.translated;
                    }
                }
            }
            catch(Exception ex)
            {
                throw;
            }
        }
        public async Task checkAllLines(srtProcessingDtoRequset srt)
        {
            try
            {
                int test = 1;
                for (int i = 0; i < srt.lines.Count(); i++)
                {
                    if (srt.srtLogicLines[i] == (int)lineType.puretext)
                    {
                        Console.WriteLine($"{test++} google");
                        srt.lines[i] =await callGoogleApi(srt.lines[i], srt.targetLang, srt.sourceLang);
                    }

                }
            }
            catch (Exception ex)
            {
                throw;
            }
        }
        public async Task<string> callGoogleApi(string text, string to, string from = "auto")
        {
            try
            {

                var url = "https://deep-translator-api.azurewebsites.net/google/";
                var body = new
                {
                    source = from,
                    target = to,
                    text = text,
                    proxies = new string[] { }
                };

                var json = JsonSerializer.Serialize(body);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(url, content);

                response.EnsureSuccessStatusCode();

                var responseString = await response.Content.ReadAsStringAsync();
                var jsonDoc = JsonDocument.Parse(responseString);
                var transctionValue = jsonDoc.RootElement.GetProperty("translation").GetString();

                return transctionValue;

            }
            catch (Exception ex)
            {
                throw;
            }
        }
        public string hashContent(string content)
        {

            int n = content.Length;

            long p = 31, m = (long)1e9 + 7;

            long hashVal = 0;

            long pPow = 1;

            for (int i = 0; i < n; ++i)
            {
                hashVal = (hashVal + (content[i] + 1) * pPow) % m;
                pPow = (pPow * p) % m;
            }
            return hashVal.ToString();

        }
        public async Task<srtProcessingDtoRequset> SrtToDto(string content)
        {
            try
            {
                srtProcessingDtoRequset dto = new srtProcessingDtoRequset
                {
                    lines = content.Split("\r\n").ToList(),
                };
                dto.srtLogicLines = Enumerable.Repeat((byte)lineType.puretext, dto.lines.Count).ToList();
                for (int i = 0; i < dto.lines.Count(); i++)
                {
                    if (dto.lines[i].IsNullOrEmpty())
                        dto.srtLogicLines[i] = (byte)lineType.logicline;
                    else if (Regex.IsMatch(dto.lines[i], @"\d{2}:\d{2}:\d{2},\d{3} --> .*"))
                    {
                        dto.srtLogicLines[i] = (byte)lineType.logicline;
                        dto.srtLogicLines[i - 1] = (byte)lineType.logicline;
                    }

                }
                return dto;
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public static async Task<string> CallQwenAsync(string apiKey, string userMessage, string fromlang = "en", string tolang = "ar")
        {
            using var http = new HttpClient();

            http.Timeout = TimeSpan.FromSeconds(120);
            http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

            var requestBody = new
            {
                model = "qwen-3-235b-a22b-instruct-2507",
                messages = new object[]
                {
new
{
    role = "system",
    content = $@"
You are a strict translation engine.

Rules:
1. Translate from {fromlang} to {tolang}.
2. Each line has an index like [0], [1], etc.
3. You MUST translate EVERY line.
4. Keep ALL indices exactly as they are.
5. Do NOT remove, reorder, or skip any index.
6. Output must contain the SAME indices with translated text.
7. Do NOT add explanations or extra text.

If any index is missing, the output is invalid.
"
},
            new { role = "user", content = userMessage }
                }
            };

            var json = JsonSerializer.Serialize(requestBody);

            var response = await http.PostAsync(
                "https://api.cerebras.ai/v1/chat/completions",
                new StringContent(json, Encoding.UTF8, "application/json")
            );

            var responseContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine(responseContent);

            if (!response.IsSuccessStatusCode)
                throw new Exception($"Qwen API Error: {responseContent}");

            using var doc = JsonDocument.Parse(responseContent);

            return doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "";
        }

    }
}

