import tempfile
import unittest
from unittest.mock import patch
from pathlib import Path
from fastapi.testclient import TestClient
import channel_bot as bot
from app import app


class ChannelTest(unittest.TestCase):
    def test_import(self):
        chat = dict(type="channel",id=-1001234567890,title="Demo")
        post = dict(chat=chat,message_id=23,audio=dict(title="Example",duration=120,performer="Tester"))
        member = dict(status="administrator")
        sent = []
        def mock(method, **params):
            if method == "getChat": return chat
            if method == "getChatMember": return member
            if method == "sendMessage": sent.append(params["text"])
        message={"message":{"chat":{"type":"private"},"from":{"id":17},"text":"/link @demo"}}
        with tempfile.TemporaryDirectory() as tmp, patch.object(bot,"DB",Path(tmp)/"test.db"), patch.object(bot,"api",mock), patch.object(bot,"BOT_ID",1,create=True):
            bot.handle({"channel_post":post})
            bot.handle({"edited_channel_post":post})
            member["status"]="member"
            bot.handle(message)
            self.assertNotIn("#",sent[-1])
            member["status"]="administrator"
            bot.handle(message)
            token=sent[-1].split("#")[1]
            client=TestClient(app)
            headers={"Authorization":"Bearer "+token}
            self.assertEqual(client.post(bot.ENDPOINT).status_code,403)
            resp=client.post(bot.ENDPOINT,headers=headers)
            self.assertEqual(resp.status_code,200)
            self.assertEqual(len(resp.json()["items"]),1)
            self.assertEqual(resp.json()["items"][0]["post"],23)
            self.assertEqual(client.post(bot.ENDPOINT,headers=headers).status_code,403)
            with patch.object(bot.time,"time",return_value=1):
                expired=bot.issue(chat["id"])
            self.assertIsNone(bot.redeem(expired))


if __name__=="__main__":
    unittest.main()
