import { useEffect, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import api, { API_BASE_URL } from '../api/client';
import { useAuth } from '../context/authStore';
import { ArrowLeft, CheckCircle2, Clock, Radio, XCircle } from 'lucide-react';

export default function SeatMapPage({ eventId, onBack }) {
  const { user } = useAuth();
  const [event, setEvent] = useState(null);
  const [activeBooking, setActiveBooking] = useState(null);
  const [message, setMessage] = useState({ type: '', text: '' });
  const [connected, setConnected] = useState(false);

  const loadEvent = async () => {
    const { data } = await api.get(`/events/${eventId}`);
    setEvent(data);
  };

 useEffect(() => {
    let ignore = false;

    async function fetchInitial() {
      const { data } = await api.get(`/events/${eventId}`);
      if (!ignore) setEvent(data);
    }
    fetchInitial();

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(`${API_BASE_URL}/hubs/slots`)
      .withAutomaticReconnect()
      .build();

    connection.on('SlotUpdated', (update) => {
      setEvent((prev) => {
        if (!prev) return prev;
        return {
          ...prev,
          seats: prev.seats.map((s) =>
            s.id === update.seatSlotId
              ? {
                  ...s,
                  status: update.status,
                  heldByUserId: update.heldByUserId,
                  holdExpiresAt: update.holdExpiresAt,
                }
              : s
          ),
        };
      });
    });

    connection
      .start()
      .then(() => {
        if (!ignore) setConnected(true);
        return connection.invoke('JoinEventRoom', eventId);
      })
      .catch((err) => console.error('SignalR error:', err));

    return () => {
      ignore = true;
      connection.stop();
    };
  }, [eventId]);


  const handleHoldSeat = async (seat) => {
    setMessage({ type: '', text: '' });
    try {
      const { data } = await api.post('/bookings/hold', { seatSlotId: seat.id });
      setActiveBooking(data);
      setMessage({
        type: 'success',
        text: `Seat ${data.seatNumber} held for 10 minutes! Confirm below to lock it.`,
      });
    } catch (err) {
      setMessage({
        type: 'error',
        text: err.response?.data?.message || 'Could not hold seat.',
      });
      loadEvent();
    }
  };

  const handleConfirm = async () => {
    if (!activeBooking) return;
    try {
      const { data } = await api.post(`/bookings/${activeBooking.id}/confirm`);
      setActiveBooking(null);
      setMessage({ type: 'success', text: `Booking confirmed for seat ${data.seatNumber}!` });
    } catch (err) {
      setMessage({ type: 'error', text: err.response?.data?.message || 'Confirm failed.' });
    }
  };

  const handleCancelHold = async () => {
    if (!activeBooking) return;
    try {
      await api.post(`/bookings/${activeBooking.id}/cancel`);
      setActiveBooking(null);
      setMessage({ type: 'info', text: 'Hold released. Seat is available again.' });
    } catch (err) {
      setMessage({ type: 'error', text: err.response?.data?.message || 'Cancel failed.' });
    }
  };

  if (!event) return <p className="text-slate-400">Loading seat map...</p>;

  return (
    <div>
      <div className="flex flex-wrap items-center justify-between gap-4 mb-6">
        <button
          onClick={onBack}
          className="flex items-center gap-2 text-sm text-slate-300 hover:text-white cursor-pointer"
        >
          <ArrowLeft className="w-4 h-4" /> Back to Events
        </button>

        <span
          className={`flex items-center gap-1.5 text-xs px-3 py-1 rounded-full border ${
            connected
              ? 'bg-emerald-500/10 border-emerald-500/30 text-emerald-300'
              : 'bg-slate-800 border-slate-700 text-slate-400'
          }`}
        >
          <Radio className="w-3.5 h-3.5" />
          {connected ? 'Live SignalR Connected' : 'Connecting...'}
        </span>
      </div>

      <div className="mb-6">
        <h2 className="text-2xl font-bold">{event.title}</h2>
        <p className="text-sm text-slate-400">
          {event.venue} • ₹{event.price} per seat
        </p>
      </div>

      {message.text && (
        <div
          className={`mb-5 p-3.5 rounded-xl border text-sm ${
            message.type === 'error'
              ? 'bg-rose-500/10 border-rose-500/30 text-rose-300'
              : 'bg-emerald-500/10 border-emerald-500/30 text-emerald-300'
          }`}
        >
          {message.text}
        </div>
      )}

      {activeBooking && (
        <div className="mb-6 p-4 rounded-xl bg-amber-500/10 border border-amber-500/30 flex flex-wrap items-center justify-between gap-4">
          <div className="flex items-center gap-3">
            <Clock className="w-5 h-5 text-amber-400" />
            <div>
              <p className="font-semibold text-amber-200">
                Seat {activeBooking.seatNumber} Held (₹{activeBooking.amount})
              </p>
              <p className="text-xs text-amber-300/80">
                Expires at {new Date(activeBooking.holdExpiresAt).toLocaleTimeString()}
              </p>
            </div>
          </div>
          <div className="flex gap-2">
            <button
              onClick={handleConfirm}
              className="flex items-center gap-1.5 px-4 py-2 rounded-lg bg-emerald-600 hover:bg-emerald-500 text-sm font-medium cursor-pointer"
            >
              <CheckCircle2 className="w-4 h-4" /> Confirm Booking
            </button>
            <button
              onClick={handleCancelHold}
              className="flex items-center gap-1.5 px-4 py-2 rounded-lg bg-slate-800 hover:bg-slate-700 text-sm font-medium cursor-pointer"
            >
              <XCircle className="w-4 h-4" /> Release
            </button>
          </div>
        </div>
      )}

      {/* Legend */}
      <div className="flex flex-wrap gap-5 text-xs text-slate-300 mb-5">
        <span className="flex items-center gap-2">
          <span className="w-3.5 h-3.5 rounded bg-emerald-500/30 border border-emerald-500" /> Available
        </span>
        <span className="flex items-center gap-2">
          <span className="w-3.5 h-3.5 rounded bg-amber-500/30 border border-amber-500" /> Held (10m Lock)
        </span>
        <span className="flex items-center gap-2">
          <span className="w-3.5 h-3.5 rounded bg-rose-500/30 border border-rose-500" /> Booked
        </span>
      </div>

      {/* Seat Grid */}
      <div className="grid grid-cols-5 sm:grid-cols-8 md:grid-cols-10 gap-3 p-6 bg-slate-900 border border-slate-800 rounded-2xl">
        {event.seats.map((seat) => {
          const isAvailable = seat.status === 0;
          const isHeld = seat.status === 1;
          const isMine = seat.heldByUserId === user?.userId;

          let style = 'bg-rose-500/20 border-rose-500/40 text-rose-300 cursor-not-allowed';
          if (isAvailable) {
            style = 'bg-emerald-500/15 border-emerald-500/50 text-emerald-300 hover:bg-emerald-500/30 cursor-pointer';
          } else if (isHeld) {
            style = isMine
              ? 'bg-amber-500/30 border-amber-400 text-amber-200 cursor-not-allowed'
              : 'bg-amber-500/15 border-amber-500/40 text-amber-300 cursor-not-allowed';
          }

          return (
            <button
              key={seat.id}
              disabled={!isAvailable}
              onClick={() => handleHoldSeat(seat)}
              className={`py-3 rounded-lg border text-sm font-semibold transition ${style}`}
              title={isAvailable ? 'Click to hold seat' : isHeld ? 'Currently held' : 'Booked'}
            >
              {seat.seatNumber}
            </button>
          );
        })}
      </div>
    </div>
  );
}